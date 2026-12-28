import { open as openGuest } from "./Kern.Guest.mjs";
import { browserHttp } from "./fetch.mjs";
export * from "./Kern.Guest.mjs";

function encode(value) {
	const json = JSON.stringify(value);
	if (json === undefined) throw new TypeError("Ожидалось значение JSON");
	return json;
}

export async function open({ handlers = {}, modules, ...options } = {}) {
	let active = false;
	let signal;
	const http = browserHttp(() => signal);
	const callbacks = new Map(Object.entries(handlers));
	function invoke(name, json) {
		try {
			const handler = callbacks.get(name);
			if (typeof handler !== "function") throw new Error("Неизвестный обработчик JavaScript: " + name);
			const value = handler(JSON.parse(json));
			if (typeof value?.then === "function") {
				Promise.resolve(value).catch(() => {});
				throw new Error("Обработчик JavaScript должен быть синхронным");
			}
			return "0" + encode(value);
		} catch (error) {
			return "1" + (error?.message ?? String(error));
		}
	}
	let guest = await openGuest({ ...options, modules: { ...modules, kern: { invoke, ...http.imports } } });
	return {
		failure: guest.failure,
		async Run(args, options = {}) {
			if (!guest) throw new Error("Страница закрыта");
			if (active) throw new Error("Программа уже выполняется");
			http.reset();
			active = true;
			signal = options.signal;
			try {
				signal?.throwIfAborted();
				const code = await guest.Run(args, options);
				signal?.throwIfAborted();
				return code;
			} finally {
				signal = undefined;
				active = false;
				http.reset();
			}
		},
		async call(name, value) {
			try {
				if (!guest) throw new Error("Страница закрыта");
				const answer = await guest.Dispatch(name, encode(value));
				if (answer[0] !== "0") return { err: answer.slice(1) };
				return { ok: JSON.parse(answer.slice(1)) };
			} catch (error) {
				return { err: error?.message ?? String(error) };
			}
		},
		async close() {
			const page = guest;
			guest = null;
			callbacks.clear();
			http.reset();
			await page?.close();
		}
	};
}
export async function run({ arguments: args = [], signal, ...options } = {}) {
	const result = { schemaVersion: 1, completionKind: "normal", exitCode: null,
		primaryFailure: null, cleanupFailures: [] };
	let page;
	let phase = "instantiation";
	try {
		signal?.throwIfAborted();
		page = await open(options);
		phase = "execution";
		result.exitCode = await page.Run(args, { signal: signal ?? undefined });
	} catch (error) {
		result.completionKind = signal?.aborted ? "callerCancellation" : "hostFailure";
		result.primaryFailure = { phase, code: error?.name ?? "Error", message: error?.message ?? String(error) };
	} finally {
		try {
			await page?.close();
		} catch (error) {
			const failure = { phase: "cleanup", code: error?.name ?? "Error", message: error?.message ?? String(error) };
			result.cleanupFailures.push(failure);
			result.primaryFailure ??= failure;
			if (result.completionKind === "normal") result.completionKind = "hostFailure";
		}
	}
	return result;
}
