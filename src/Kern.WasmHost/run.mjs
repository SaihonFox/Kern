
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
