
export interface NetWasmRunOptions extends NetWasmPageOpenOptions {
	arguments?: readonly string[];
	signal?: AbortSignal | null;
}
export interface NetWasmExecutionFailure {
	readonly phase: "validation" | "instantiation" | "execution" | "observation" | "cleanup" | "output";
	readonly code: string;
	readonly message: string;
	readonly detail?: string;
}
export interface NetWasmExecutionResult {
	readonly schemaVersion: 1;
	readonly completionKind: "normal" | "managedFailure" | "managedCancellation" | "callerCancellation" | "contractFailure" | "hostFailure";
	readonly exitCode: number | null;
	readonly primaryFailure: NetWasmExecutionFailure | null;
	readonly cleanupFailures: readonly NetWasmExecutionFailure[];
}
export declare function run(options?: NetWasmRunOptions): Promise<NetWasmExecutionResult>;
