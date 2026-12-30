using System.Diagnostics;
using System.Text;
using Kern.Cli;

namespace Kern.Tests.Features.Support;

/// <summary>
/// Собранный <c>kernc exe</c> хост, запущенный с отладочными флагами. Читает stderr до
/// объявления отладочного сервера, затем продолжает собирать остальной вывод.
/// </summary>
internal sealed class ExeDebugHost : IDisposable
{
	private readonly StringBuilder _stderr = new();
	private readonly Task _errorPump;
	private bool _disposed;

	private ExeDebugHost(string root, string host, Process process, int port, string announcement, string initialError)
	{
		Root = root;
		Host = host;
		Process = process;
		Port = port;
		Announcement = announcement;
		_stderr.Append(initialError);
		_errorPump = Task.Run(async () =>
		{
			while (await process.StandardError.ReadLineAsync() is { } line)
				lock (_stderr)
					_stderr.AppendLine(line);
		});
	}

	public string Root { get; }
	public string Host { get; }
	public Process Process { get; }
	public int Port { get; }
	public string Announcement { get; }
	public int ProcessId => Process.Id;

	public string Error
	{
		get
		{
			lock (_stderr)
				return _stderr.ToString();
		}
	}

	/// <summary>Собрать проект по соглашению с <c>src/main.kern</c> и вернуть корень.</summary>
	public static string Build(string source)
	{
		string root = Path.Combine(Path.GetTempPath(), "kern-exe-debug-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(root, "src"));
		File.WriteAllText(Path.Combine(root, "src", "main.kern"), source, new UTF8Encoding(false));
		var stdout = new StringWriter();
		var stderr = new StringWriter();
		int code = KernCli.Run(["exe", "--full", root], stdout, stderr);
		if (code != 0)
		{
			Delete(root);
			throw new InvalidOperationException($"kernc exe завершился с кодом {code}: {stderr}");
		}

		return root;
	}

	public static ExeDebugHost BuildAndStart(string source, params string[] hostArguments)
	{
		string root = Build(source);
		try
		{
			return Start(root, hostArguments);
		}
		catch
		{
			Delete(root);
			throw;
		}
	}

	/// <summary>Запустить хост и прочитать объявление отладочного сервера.</summary>
	public static ExeDebugHost Start(string root, params string[] hostArguments)
	{
		Process process = Process.Start(CreateStartInfo(root, hostArguments))
			?? throw new InvalidOperationException("не удалось запустить хост Kern");
		try
		{
			var lines = new List<string>();
			string? announcement = null;
			while (announcement is null)
			{
				string? line;
				try
				{
					line = process.StandardError.ReadLineAsync()
						.WaitAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();
				}
				catch (TimeoutException)
				{
					throw new InvalidOperationException("хост не напечатал объявление отладки за 20 секунд");
				}

				if (line is null)
					throw new InvalidOperationException(
						$"процесс завершился до объявления отладки: {string.Join(Environment.NewLine, lines)}");
				lines.Add(line);
				if (line.StartsWith("отладка: процесс ", StringComparison.Ordinal))
					announcement = line;
			}

			int pid = ParseNumber(announcement, "процесс ", ",");
			int port = ParseNumber(announcement, "порт ", ";");
			if (pid != process.Id)
				throw new InvalidOperationException($"PID в объявлении {pid} не совпадает с {process.Id}");
			string host = HostPath(root);
			string initialError = string.Join(Environment.NewLine, lines) + Environment.NewLine;
			return new ExeDebugHost(root, host, process, port, announcement, initialError);
		}
		catch
		{
			if (!process.HasExited)
				process.Kill();
			process.Dispose();
			throw;
		}
	}

	/// <summary>Запустить хост без отладки и дождаться завершения.</summary>
	public static (int Code, string Stdout, string Stderr) RunHost(string root, params string[] hostArguments)
	{
		ProcessStartInfo start = CreateStartInfo(root, hostArguments);
		using Process process = Process.Start(start)
			?? throw new InvalidOperationException("не удалось запустить хост Kern");
		Task<string> stdout = process.StandardOutput.ReadToEndAsync();
		Task<string> stderr = process.StandardError.ReadToEndAsync();
		if (!process.WaitForExit(20_000))
		{
			process.Kill();
			throw new TimeoutException("хост Kern не завершился за 20 секунд");
		}

		Task.WaitAll(stdout, stderr);
		return (process.ExitCode, stdout.Result, stderr.Result);
	}

	public static string HostPath(string root)
	{
		string name = new DirectoryInfo(root).Name;
		return Path.Combine(root, "dist", OperatingSystem.IsWindows() ? name + ".exe" : name);
	}

	public string? ReadOutputLine(TimeSpan timeout)
	{
		try
		{
			return Process.StandardOutput.ReadLineAsync().WaitAsync(timeout).GetAwaiter().GetResult();
		}
		catch (TimeoutException)
		{
			throw new TimeoutException("хост не вывел строку вовремя");
		}
	}

	/// <summary>Дождаться завершения процесса и собрать остаток stderr.</summary>
	public int Finish(TimeSpan timeout)
	{
		if (!Process.WaitForExit((int)timeout.TotalMilliseconds))
			throw new TimeoutException("процесс хоста не завершился вовремя");
		_errorPump.Wait(TimeSpan.FromSeconds(3));
		return Process.ExitCode;
	}

	public static void Delete(string root)
	{
		try
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
		}
	}

	private static ProcessStartInfo CreateStartInfo(string root, params string[] hostArguments)
	{
		var start = new ProcessStartInfo(HostPath(root))
		{
			WorkingDirectory = root,
			UseShellExecute = false,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8,
		};
		foreach (string argument in hostArguments)
			start.ArgumentList.Add(argument);
		return start;
	}

	private static int ParseNumber(string line, string prefix, string suffix)
	{
		int start = line.IndexOf(prefix, StringComparison.Ordinal);
		if (start < 0)
			throw new InvalidOperationException($"не удалось разобрать объявление отладки: {line}");
		start += prefix.Length;
		int end = line.IndexOf(suffix, start, StringComparison.Ordinal);
		if (end < 0 || !int.TryParse(line[start..end], out int value))
			throw new InvalidOperationException($"не удалось разобрать объявление отладки: {line}");
		return value;
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		try
		{
			if (!Process.HasExited)
				Process.Kill(entireProcessTree: true);
			Process.WaitForExit(5_000);
			_errorPump.Wait(TimeSpan.FromSeconds(2));
		}
		catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
		{
		}

		Process.Dispose();
		Delete(Root);
	}
}
