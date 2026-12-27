// Таблица имён символов Unicode для \N{...}. Для генерации нужен Python 3.15.
import { execFileSync } from "node:child_process";
import { writeFileSync } from "node:fs";
import { brotliCompressSync } from "node:zlib";

const names = execFileSync("python", ["-c", [
	"import sys, unicodedata as u",
	"assert u.unidata_version == '17.0.0'",
	"names = [(name, cp) for cp in range(0x110000) if (name := u.name(chr(cp), ''))]",
	"sys.stdout.buffer.write(b''.join(f'{name}\\t{cp:X}\\n'.encode('ascii') for name, cp in sorted(names)))",
].join("\n")], { maxBuffer: 16 * 1024 * 1024 });
writeFileSync(new URL("../src/Kern.Compiler/Lexing/UnicodeNames.br", import.meta.url), brotliCompressSync(names));
