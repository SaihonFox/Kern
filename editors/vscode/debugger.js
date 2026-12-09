const fs = require('fs');
const path = require('path');
const { DebugAdapterExecutable, commands, debug, window, workspace } = require('vscode');

const attachConfiguration = { type: 'kern', request: 'attach', name: 'Kern: Attach to PID' };

function isProject(directory) {
	return fs.existsSync(path.join(directory, 'build.kern')) ||
		fs.existsSync(path.join(directory, 'main.kern')) ||
		fs.existsSync(path.join(directory, 'src', 'main.kern'));
}

function launchSource(folder) {
	const active = window.activeTextEditor?.document;
	if (active?.languageId === 'kern' && active.uri.scheme === 'file') {
		const file = active.uri.fsPath;
		const root = workspace.getWorkspaceFolder(active.uri)?.uri.fsPath;
		for (let directory = path.dirname(file); ; directory = path.dirname(directory)) {
			if (isProject(directory))
				return directory;
			if (directory === root || directory === path.dirname(directory) || !root)
				break;
		}
		return file;
	}
	const root = folder?.uri.fsPath ?? workspace.workspaceFolders?.[0]?.uri.fsPath;
	return root && isProject(root) ? root : undefined;
}

function registerDebugger(context, resolveCommand) {
	context.subscriptions.push(
		commands.registerCommand('kern.debug.attachToPid', () => {
			const active = window.activeTextEditor?.document;
			const folder = (active && workspace.getWorkspaceFolder(active.uri)) ?? workspace.workspaceFolders?.[0];
			return debug.startDebugging(folder, { ...attachConfiguration });
		}),
		debug.registerDebugConfigurationProvider('kern', {
			async resolveDebugConfiguration(folder, configuration) {
				if (!workspace.isTrusted) {
					window.showErrorMessage('Kern: запуск доступен в доверенной рабочей области.');
					return undefined;
				}
				if (configuration.request === 'attach') {
					const entered = configuration.processId ?? await window.showInputBox({
						prompt: 'PID процесса, запущенного с kernc run --debug-wait',
						validateInput: value => validPid(value) ? undefined : 'Введите положительный PID.'
					});
					if (entered === undefined)
						return undefined;
					if (!validPid(entered)) {
						window.showErrorMessage('Kern: processId должен быть положительным PID.');
						return undefined;
					}
					return { ...configuration, type: 'kern', processId: Number(entered) };
				}
				const program = configuration.program || launchSource(folder);
				if (!program) {
					window.showInformationMessage('Kern: откройте файл .kern или укажите program в launch.json.');
					return undefined;
				}
				return { type: 'kern', request: 'launch', name: 'Kern: Run', ...configuration, program };
			}
		}),
		debug.registerDebugAdapterDescriptorFactory('kern', {
			createDebugAdapterDescriptor(session) {
				const { program, args = [] } = session.configuration;
				const command = resolveCommand();
				const base = session.workspaceFolder?.uri.fsPath ?? process.cwd();
				if (session.configuration.request === 'attach')
					return new DebugAdapterExecutable(command,
						['debug', '--dap-stdio', '--attach', String(session.configuration.processId)], { cwd: base });
				const source = path.resolve(base, program);
				const cwd = fs.statSync(source, { throwIfNoEntry: false })?.isDirectory() ? source : path.dirname(source);
				return new DebugAdapterExecutable(command, ['debug', '--dap-stdio', source, '--', ...args], { cwd });
			}
		})
	);
}

function validPid(value) {
	return /^\d+$/.test(String(value)) && Number(value) > 0 && Number(value) <= 2147483647;
}

module.exports = { registerDebugger };
