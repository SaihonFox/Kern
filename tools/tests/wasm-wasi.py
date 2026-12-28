"""Проверка опубликованных компонентов с Wasmtime Preview 2."""
from pathlib import Path
import subprocess
import sys
import tempfile
import time


def run(component, *options):
    result = subprocess.run([wasmtime, "run", *options, component], capture_output=True,
                            timeout=90, encoding="utf-8", errors="replace")
    if result.returncode:
        raise RuntimeError(result.stderr)
    return result.stdout.splitlines()


wasmtime, timers, files = sys.argv[1:]
started = time.monotonic()
lines = run(timers)
if lines != ["10", "40", "timers passed"] or time.monotonic() - started < 0.045:
    raise RuntimeError(lines)

with tempfile.TemporaryDirectory() as root:
    lines = run(files, "--dir", f"{root}::/data")
    if len(lines) != 13 or lines[-1] != "true" or not all(line.startswith("Ok(") for line in lines[:-1]):
        raise RuntimeError(lines)
    data = Path(root)
    if (data / "x").read_text(encoding="utf-8") != "Привет!" or (data / "y").read_bytes() != b"1\n2\n":
        raise RuntimeError("Неверное содержимое файлов WASI")
    if {entry.name for entry in data.iterdir()} != {"x", "y"}:
        raise RuntimeError("Остались временные файлы WASI")

lines = run(files)
if len(lines) != 13 or not lines[0].startswith("Err(") or lines[-1] != "false":
    raise RuntimeError(lines)
print("WASI OK")
