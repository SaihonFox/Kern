export type TokenKind = "plain" | "comment" | "keyword" | "string" | "number" | "type" | "fn" | "attr" | "op" | "punct";

export type Token = { text: string; kind: TokenKind };

const KEYWORDS = new Set([
	"fun",
	"unit",
	"type",
	"match",
	"loop",
	"stop",
	"next",
	"if",
	"else",
	"ret",
	"var",
	"use",
	"dispose",
	"async",
	"await",
	"yield",
	"op",
	"project",
	"in",
	"is",
	"as",
	"shared",
	"out",
	"true",
	"false",
	"nil",
	"none",
	"self",
]);

const TYPES = new Set([
	"i8",
	"i16",
	"i32",
	"i64",
	"u8",
	"u16",
	"u32",
	"u64",
	"f32",
	"f64",
	"bool",
	"char",
	"str",
	"void",
	"never",
	"any",
	"object",
	"unit",
	"list",
	"array",
	"dict",
	"map",
	"set",
	"tuple",
	"seq",
	"result",
	"shared",
	"datetime",
	"rational",
	"vec2",
	"vec3",
	"vec4",
]);

const PUNCT = new Set(["(", ")", "{", "}", "[", "]", ",", ";", ":", ">", "<"]);
const OPERATORS = new Set(["+", "-", "*", "/", "%", "=", "!", "&", "|", "^", "~", "?", ".", "$", "#", "@", "\\"]);
const ID_START = /[A-Za-z_]/;
const ID_PART = /[A-Za-z0-9_!]/;

function readQuoted(source: string, start: number, quote: string): number {
	let i = start + 1;
	while (i < source.length) {
		const ch = source[i];
		if (ch === "\\") {
			i += 2;
			continue;
		}
		if (ch === quote) return i + 1;
		if (ch === "\n") return i;
		i++;
	}
	return i;
}

function readNumber(source: string, start: number): number {
	let i = start;
	if (source[i] === "0" && /[xXbBhH]/.test(source[i + 1] ?? "")) {
		i += 2;
		while (i < source.length && /[0-9a-fA-F_]/.test(source[i])) i++;
		return i;
	}
	while (i < source.length && /[0-9_]/.test(source[i])) i++;
	if (source[i] === "." && /[0-9]/.test(source[i + 1] ?? "")) {
		i++;
		while (i < source.length && /[0-9_]/.test(source[i])) i++;
	}
	if (/[eE]/.test(source[i] ?? "") && /[0-9+-]/.test(source[i + 1] ?? "")) {
		i += 2;
		while (i < source.length && /[0-9_]/.test(source[i])) i++;
	}
	return i;
}

function tokenize(source: string, keywords: Set<string>): Token[] {
	const tokens: Token[] = [];
	let i = 0;
	let buffer = "";

	const flush = () => {
		if (!buffer) return;
		tokens.push({ text: buffer, kind: "plain" });
		buffer = "";
	};

	while (i < source.length) {
		const ch = source[i];
		const next = source[i + 1] ?? "";

		if (ch === "/" && next === "/") {
			flush();
			let end = source.indexOf("\n", i);
			if (end < 0) end = source.length;
			tokens.push({ text: source.slice(i, end), kind: "comment" });
			i = end;
			continue;
		}

		if (ch === "/" && next === "*") {
			flush();
			let end = source.indexOf("*/", i + 2);
			end = end < 0 ? source.length : end + 2;
			tokens.push({ text: source.slice(i, end), kind: "comment" });
			i = end;
			continue;
		}

		if ((ch === "f" || ch === "r" || ch === "b") && next === '"') {
			flush();
			const end = readQuoted(source, i + 1, '"');
			tokens.push({ text: source.slice(i, end), kind: "string" });
			i = end;
			continue;
		}

		if (ch === '"' || ch === "'") {
			flush();
			const end = readQuoted(source, i, ch);
			tokens.push({ text: source.slice(i, end), kind: "string" });
			i = end;
			continue;
		}

		if (ch === "#" && next === "[") {
			flush();
			let end = source.indexOf("]", i + 2);
			end = end < 0 ? source.length : end + 1;
			tokens.push({ text: source.slice(i, end), kind: "attr" });
			i = end;
			continue;
		}

		if (/[0-9]/.test(ch) || (ch === "." && /[0-9]/.test(next))) {
			flush();
			const end = readNumber(source, i);
			tokens.push({ text: source.slice(i, end), kind: "number" });
			i = end;
			continue;
		}

		if (ID_START.test(ch)) {
			flush();
			let end = i + 1;
			while (end < source.length && ID_PART.test(source[end])) end++;
			const word = source.slice(i, end);
			let kind: TokenKind = "plain";
			if (keywords.has(word)) kind = "keyword";
			else if (TYPES.has(word)) kind = "type";
			else if (/^[A-Z]/.test(word)) kind = "type";
			else {
				let look = end;
				while (look < source.length && /\s/.test(source[look])) look++;
				if (source[look] === "(") kind = "fn";
			}
			tokens.push({ text: word, kind });
			i = end;
			continue;
		}

		if (OPERATORS.has(ch)) {
			flush();
			tokens.push({ text: ch, kind: "op" });
			i++;
			continue;
		}

		if (PUNCT.has(ch)) {
			flush();
			tokens.push({ text: ch, kind: "punct" });
			i++;
			continue;
		}

		buffer += ch;
		i++;
	}

	flush();
	return tokens;
}

/** Split a token stream into lines, preserving token kinds across newlines. */
export function toLines(tokens: Token[]): Token[][] {
	const lines: Token[][] = [[]];
	for (const token of tokens) {
		const parts = token.text.split("\n");
		parts.forEach((part, index) => {
			if (index > 0) lines.push([]);
			if (part.length) lines[lines.length - 1].push({ text: part, kind: token.kind });
		});
	}
	return lines;
}

export function highlightKern(source: string): Token[][] {
	return toLines(tokenize(source, KEYWORDS));
}

/**
 * Lightweight highlighter for snippets that are not Kern (shell, JSON, dotnet).
 * Shared token kinds keep the palette consistent across the site.
 */
export function highlightGeneric(source: string, language: "bash" | "json" | "text"): Token[][] {
	if (language === "text") return toLines([{ text: source, kind: "plain" }]);

	if (language === "json") {
		const tokens: Token[] = [];
		const pattern = /("(?:\\.|[^"\\])*")(\s*:)?|(\b-?\d+(?:\.\d+)?\b)|\b(true|false|null)\b/g;
		let last = 0;
		for (const match of source.matchAll(pattern)) {
			const index = match.index ?? 0;
			if (index > last) tokens.push({ text: source.slice(last, index), kind: "plain" });
			if (match[1]) {
				tokens.push({ text: match[1], kind: match[2] ? "type" : "string" });
				if (match[2]) tokens.push({ text: match[2], kind: "punct" });
			} else if (match[3]) {
				tokens.push({ text: match[3], kind: "number" });
			} else if (match[4]) {
				tokens.push({ text: match[4], kind: "keyword" });
			}
			last = index + match[0].length;
		}
		if (last < source.length) tokens.push({ text: source.slice(last), kind: "plain" });
		return toLines(tokens);
	}

	const tokens: Token[] = [];
	const lines = source.split("\n");
	lines.forEach((line, index) => {
		if (line.trimStart().startsWith("#")) {
			tokens.push({ text: line, kind: "comment" });
		} else {
			const commentAt = line.indexOf(" #");
			if (commentAt >= 0) {
				tokens.push({ text: line.slice(0, commentAt), kind: "plain" });
				tokens.push({ text: line.slice(commentAt), kind: "comment" });
			} else {
				const prompt = line.match(/^(\$|>|#)\s/);
				if (prompt) {
					tokens.push({ text: prompt[1], kind: "fn" });
					tokens.push({ text: line.slice(1), kind: "plain" });
				} else {
					const first = line.match(/^(\s*)([a-zA-Z][\w-]*)/);
					if (first) {
						tokens.push({ text: first[1], kind: "plain" });
						tokens.push({ text: first[2], kind: "fn" });
						tokens.push({ text: line.slice(first[0].length), kind: "plain" });
					} else {
						tokens.push({ text: line, kind: "plain" });
					}
				}
			}
		}
		if (index < lines.length - 1) tokens.push({ text: "\n", kind: "plain" });
	});
	return toLines(tokens);
}
