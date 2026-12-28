import type { NetWasmPageOpenOptions as Options, NetWasmPageModule as Guest } from "./Kern.Guest.mjs";
export * from "./Kern.Guest.mjs";

export type Json = null | boolean | number | string | Json[] | { [key: string]: Json };
export interface NetWasmPageOpenOptions extends Options {
	handlers?: Record<string, (value: Json) => Json>;
}
export interface NetWasmPageModule extends Omit<Guest, "Dispatch"> {
	call(name: string, value: Json): Promise<{ ok: Json } | { err: string }>;
}
export declare function open(options?: NetWasmPageOpenOptions): Promise<NetWasmPageModule>;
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
