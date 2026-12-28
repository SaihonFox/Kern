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
        if self.path == "/echo":
            body = self.rfile.read(int(self.headers["Content-Length"]))
            self.send_response(200)
            self.end_headers()
            self.wfile.write(body)
            return
        self.server.result = self.rfile.read(int(self.headers["Content-Length"])).decode()
        self.send_response(204)
        self.end_headers()
        self.server.done.set()

    def do_GET(self):
        if self.path == "/offline":
            self.close_connection = True
            return
        if self.path == "/slow":
            self.server.done.wait(10)
            return
        if self.path in ("/ok", "/missing"):
            try:
                self.send_response(200 if self.path == "/ok" else 404)
                self.send_header("X-Test", "header")
                self.end_headers()
                self.wfile.write("Привет".encode() if self.path == "/ok" else b"missing")
            except ConnectionError:
                # Второй запуск прерывает запрос через AbortSignal.
                if self.path != "/ok":
                    raise
            return
        if self.path != "/test":
            return super().do_GET()
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.end_headers()
        if "--json" in sys.argv:
            self.wfile.write(b"""<body><script type="module">
                import { run } from "./Kern.WasmHost.mjs";
                const lines = [];
                try {
                    const result = await run({stdout: line => lines.push(line)});
                    if (result.exitCode !== 0) throw Error(JSON.stringify(result));
                    await fetch("/result", {method:"POST", body:lines.join("\\n")});
                } catch (e) { await fetch("/result", {method:"POST", body:String(e.stack ?? e)}); }
            </script>""")
            return
        if "--http" in sys.argv:
            self.wfile.write(b"""<body><script type="module">
                import { run } from "./Kern.WasmHost.mjs";
                const original = window.fetch;
                let slow, caller, inflight;
                window.fetch = (url, options) => {
                    if (url.pathname === "/slow") slow = options.signal;
                    if (caller && url.pathname === "/ok") {
                        inflight = options.signal;
                        queueMicrotask(() => caller.abort());
                    }
                    return original(url, options);
                };
                const lines = [];
                try {
                    const result = await run({stdout: x => lines.push(x), stderr: x => lines.push(x)});
                    if (result.exitCode !== 0 || !slow?.aborted) throw Error(JSON.stringify(result));
                    caller = new AbortController();
                    const cancelled = await run({signal: caller.signal});
                    if (cancelled.completionKind !== "callerCancellation" || !inflight?.aborted)
                        throw Error(JSON.stringify(cancelled));
                    await fetch("/result", {method:"POST", body:lines.join("|")});
                } catch (e) {
                    await fetch("/result", {method:"POST", body:JSON.stringify(lines) + String(e.stack ?? e)});
                }
            </script>""")
            return
        if "--timers" in sys.argv:
            self.wfile.write(b"""<body><script type="module">
                import { open } from "./Kern.WasmHost.mjs";
                const lines = [];
                try {
                    const page = await open({stdout: line => lines.push(line), stderr: line => lines.push(line)});
                    try {
                        for (let i = 0; i < 2; i++) {
                            lines.length = 0;
                            let tick = false;
                            const start = performance.now();
                            const result = page.Run([]);
                            setTimeout(() => { tick = true; }, 1);
                            if (await result !== 0 || !tick || performance.now() - start < 40 ||
                                lines.join("|") !== "10|40|timers passed") throw Error(JSON.stringify(lines));
                        }
                    } finally { await page.close(); }
                    await fetch("/result", {method:"POST", body:"timers ok"});
                } catch (e) { await fetch("/result", {method:"POST", body:String(e.stack ?? e)}); }
            </script>""")
            return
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
        if path == "test" and "--json" in sys.argv and dom != expected[0]:
            raise RuntimeError(dom[-1800:])
        for text in expected:
            if text not in dom:
                raise RuntimeError(dom[-1800:])


site = Path(sys.argv[1]).resolve(strict=True)
handler = functools.partial(Handler, directory=site)
with http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
    threading.Thread(target=server.serve_forever, daemon=True).start()
    try:
        if "--json" in sys.argv:
            kernc, wasmtime, component = sys.argv[4:]
            source = Path(__file__).with_name("wasm-json.kern")
            cli = subprocess.check_output([kernc, "run", source], encoding="utf-8", timeout=90).strip()
            wasi = subprocess.check_output([wasmtime, "run", component], encoding="utf-8", timeout=90).strip()
            if not cli or wasi != cli:
                raise RuntimeError(f"CLI {cli!r} / WASI {wasi!r}")
            check(server, "test", [cli])
        elif "--timers" in sys.argv:
            check(server, "test", ["timers ok"])
        elif "--bridge" in sys.argv:
            check(server, "test", ["bridge passed"])
        elif "--http" in sys.argv:
            check(server, "test", ["true|200|Привет|header|HTTP 404: missing|true|42"])
        else:
            check(server, "?arg=Kern&arg=JS", ["код выхода 0", "Привет, Kern!\nПривет, JS!", '<pre id="error"></pre>'])
            check(server, "test", ["|".join(f"WebAssembly|Привет, {arg}!|1|4|9" for arg in "ABC")])
    finally:
        server.shutdown()
