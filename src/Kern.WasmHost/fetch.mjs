export function browserHttp(getSignal) {
	const pending = new Map();
	async function httpFetch(id, method, url, body, hasBody) {
		const request = new AbortController();
		pending.set(id, request);
		const signal = getSignal?.();
		const abort = () => request.abort();
		const timer = setTimeout(abort, 30000);
		try {
			signal?.throwIfAborted();
			signal?.addEventListener("abort", abort, { once: true });
			const target = new URL(url, document.baseURI);
			if (!["http:", "https:"].includes(target.protocol)) throw Error("Ожидался адрес HTTP или HTTPS");
			const options = { method, signal: request.signal };
			if (hasBody) {
				options.body = body;
				options.headers = { "Content-Type": "application/json; charset=utf-8" };
			}
			const reply = await fetch(target, options);
			let headers = "";
			for (const [name, value] of reply.headers) headers += name + ":" + value + "\n";
			return reply.status + "\n" + headers + "\n" + await reply.text();
		} catch (error) {
			return "0\nhttp: " + (request.signal.aborted ? "запрос отменён" : error?.message ?? String(error));
		} finally {
			clearTimeout(timer);
			signal?.removeEventListener("abort", abort);
			pending.delete(id);
		}
	}
	function httpAbort(id) {
		pending.get(id)?.abort();
	}
	return {
		imports: { httpFetch, httpAbort },
		reset() {
			for (const request of pending.values()) request.abort();
			pending.clear();
		}
	};
}
