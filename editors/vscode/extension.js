const fs = require('fs');
const path = require('path');
const { workspace, window, commands } = require('vscode');
const { LanguageClient, TransportKind } = require('vscode-languageclient/node');
const { registerDebugger } = require('./debugger');

let client;

function isFile(candidate) {
	try {
		return fs.statSync(candidate).isFile();
	} catch {
		return false;
	}
}

function executableName() {
	return process.platform === 'win32' ? 'kernc.exe' : 'kernc';
}

function repositoryRoots(context) {
	const roots = new Set();
	for (const folder of workspace.workspaceFolders || [])
		roots.add(folder.uri.fsPath);
	// editors/vscode -> корень репозитория Kern
	roots.add(path.resolve(context.extensionPath, '..', '..'));

	const result = new Set();
	for (const root of roots) {
		let current = root;
		while (current && current !== path.dirname(current)) {
			if (isFile(path.join(current, 'Kern.slnx')))
				result.add(current);
			current = path.dirname(current);
		}
		result.add(root);
	}
	return [...result];
}

/** Найти kernc в настройках, пакете, репозитории или PATH. */
function resolveServer(context) {
	const configuration = workspace.getConfiguration('kern');
	const configured = (configuration.get('lsp.command') || '').trim();
	const args = (configuration.get('lsp.args') || ['lsp'])
		.filter(argument => argument !== '--execute-project-code' || workspace.isTrusted);
	if (workspace.isTrusted && configuration.get('lsp.executeProjectCode') && !args.includes('--execute-project-code'))
		args.push('--execute-project-code');
	if (configured.length > 0)
		return { command: configured, args };

	const executable = executableName();
	const bundled = path.join(context.extensionPath, 'server', executable);
	if (isFile(bundled))
		return { command: bundled, args };

	for (const root of workspace.isTrusted ? repositoryRoots(context) : []) {
		for (const configurationName of ['Release', 'Debug']) {
			const candidate = path.join(
				root, 'src', 'Kern.Cli', 'bin', configurationName, 'net11.0', executable);
			if (isFile(candidate))
				return { command: candidate, args };
		}
	}

	// Последняя попытка: kernc может быть установлен в PATH.
	return { command: executable.replace(/\.exe$/i, ''), args };
}

async function start(context, watcher) {
	const server = resolveServer(context);
	const serverOptions = {
		command: server.command,
		args: server.args,
		transport: TransportKind.stdio,
		options: {
			cwd: workspace.workspaceFolders?.[0]?.uri.fsPath
		}
	};
	const clientOptions = {
		documentSelector: [{ scheme: 'file', language: 'kern' }],
		synchronize: {
			fileEvents: watcher
		}
	};

	client = new LanguageClient('kern-lsp', 'Kern Language Server', serverOptions, clientOptions);
	try {
		await client.start();
	} catch (error) {
		const message =
			`Kern LSP: не удалось запустить '${server.command}'. ` +
			'Соберите kernc (dotnet build src/Kern.Cli/Kern.Cli.csproj -c Release) ' +
			'или укажите полный путь в настройке kern.lsp.command.';
		window.showErrorMessage(message, 'Открыть настройки').then(action => {
			if (action === 'Открыть настройки')
				commands.executeCommand('workbench.action.openSettings', 'kern.lsp');
		});
		throw error;
	}
}

async function activate(context) {
	registerDebugger(context, () => resolveServer(context).command);
	const watcher = workspace.createFileSystemWatcher('**/*.{kern,kbc}');
	context.subscriptions.push(watcher);
	let restart = Promise.resolve();
	context.subscriptions.push(commands.registerCommand('kern.lsp.restart', () => {
		restart = restart.catch(() => {}).then(async () => {
			await deactivate();
			await start(context, watcher);
		});
		return restart;
	}));
	await start(context, watcher);
}

function deactivate() {
	const previous = client;
	client = undefined;
	return previous?.dispose();
}

module.exports = { activate, deactivate };
