import functools
import http.server
from pathlib import Path
import subprocess
import sys
import tempfile
import threading

# Запуск: python tools/tests/wasm-browser.py <каталог сборки examples/42_wasm> <путь к Chrome>
class Handler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map,
                      ".mjs": "text/javascript", ".wasm": "application/wasm"}

    def do_POST(self):
        self.server.result = self.rfile.read(int(self.headers["Content-Length"])).decode()
        self.send_response(204)
        self.end_headers()
        self.server.done.set()

    def do_GET(self):
        if self.path != "/test":
            return super().do_GET()
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.end_headers()
        if len(sys.argv) > 3 and sys.argv[3] == "--bridge":
            self.wfile.write(b"""<body><script type="module">
                import { open } from "./Kern.WasmHost.mjs";
                try {
                    const page = await open({ handlers: { wrap(value) {
                        if (value === false) throw Error("failure");
                        return { value };
                    }}});
                    if (await page.Run([])) throw Error("main");
                    const data = ["Kern", null, 42, true, { nested: [] }];
                    const reply = await page.call("echo", data);
                    if (JSON.stringify(reply) !== JSON.stringify({ok:{value:data}}))
                        throw Error(JSON.stringify(reply));
                    if ((await page.call("echo", false)).err !== "failure") throw Error("exception");
                    if (!(await page.call("missing", 0)).err) throw Error("missing");
                    if (!(await page.call("echo", 1n)).err) throw Error("invalid JSON");
                    await page.close();
                    if (!(await page.call("echo", null)).err) throw Error("closed");
                    await fetch("/result", {method:"POST", body:"bridge passed"});
                } catch (e) { await fetch("/result", {method:"POST", body:String(e.stack ?? e)}); }
            </script>""")
            return
        self.wfile.write(b"""<body><script type="module">
            import { open, run } from "./Kern.WasmHost.mjs";
            const lines = [];
            try {
                const stdout = line => lines.push(line);
                const page = await open({stdout});
                try {
                    for (const arg of ["A", "B"]) {
                        if (await page.Run([arg]) !== 0) throw Error(arg);
                    }
                } finally { await page.close(); }
                const result = await run({arguments: ["C"], stdout});
                if (result.primaryFailure || result.exitCode !== 0) throw Error(JSON.stringify(result));
                const cancelled = await run({signal: AbortSignal.abort()});
                if (cancelled.completionKind !== "callerCancellation") throw Error("abort");
                await fetch("/result", {method:"POST", body:lines.join("|")});
            } catch (e) { await fetch("/result", {method:"POST", body:String(e.stack ?? e)}); }
        </script>""")


def check(server, path, expected):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        args = [sys.argv[2], "--headless", "--disable-gpu", "--no-first-run",
                "--user-data-dir=" + profile, f"http://127.0.0.1:{server.server_port}/{path}"]
        if path == "test":
            server.done = threading.Event()
            with subprocess.Popen(args, stderr=subprocess.DEVNULL) as browser:
                try:
                    if not server.done.wait(45):
                        raise TimeoutError("Нет ответа от страницы")
                    dom = server.result
                finally:
                    browser.terminate()
        else:
            result = subprocess.run(args + ["--virtual-time-budget=30000", "--dump-dom"],
                                    capture_output=True, timeout=90, check=True)
            dom = result.stdout.decode().replace("\r", "")
        for text in expected:
            if text not in dom:
                raise RuntimeError(dom[-1800:])


site = Path(sys.argv[1]).resolve(strict=True)
handler = functools.partial(Handler, directory=site)
with http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
    threading.Thread(target=server.serve_forever, daemon=True).start()
    try:
        if "--bridge" in sys.argv:
            check(server, "test", ["bridge passed"])
        else:
            check(server, "?arg=Kern&arg=JS", ["код выхода 0", "Привет, Kern!\nПривет, JS!", '<pre id="error"></pre>'])
            check(server, "test", ["|".join(f"WebAssembly|Привет, {arg}!|1|4|9" for arg in "ABC")])
    finally:
        server.shutdown()
