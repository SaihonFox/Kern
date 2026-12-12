using Kern.Cli.Build;
using Kern.Cli.Infrastructure;

namespace Kern.Cli.Commands;

/// <summary>
/// <c>kernc wasm &lt;файл.kern|папка&gt; [-o &lt;файл.wasm&gt;]</c>: WASI Preview 2
/// компонент со встроенным байткодом или браузерная сборка (docs/WASM.md). Компиляция и публикация
/// разделены: сначала обычный <c>.kbc</c>, затем <c>dotnet publish</c> NetWasm-хоста.
/// </summary>
internal static class WasmCommand
{
	public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
	{
		if (!SourceArguments.TryParse(
			args, "wasm", allowOutput: true, allowProgramArguments: false, stderr,
			out string path, out SourceKind kind, out string? output, out _, out CliOptions options))
			return 2;

		if (options.Native || options.TargetRid is not (null or "wasi" or "browser"))
		{
			stderr.WriteLine("ошибка: для wasm используйте --target wasi или browser без --native");
			return 2;
		}

		try
		{
			stdout.WriteLine(WasmCompiler.Build(path, kind, output, options, stderr));
			return 0;
		}
		catch (Exception exception) when (exception is BuildException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
		{
			stderr.WriteLine($"ошибка: {exception.Message}");
			return 1;
		}
	}
}
