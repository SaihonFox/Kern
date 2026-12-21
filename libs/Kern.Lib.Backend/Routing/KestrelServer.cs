using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Kern.Lib.Backend.Http;
using Kern.Vm.Execution;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Kern.Lib.Backend.Routing;

/// <summary>Адаптер ASP.NET Core. Обработчики Kern выполняются только в цикле VM.</summary>
internal static class KestrelServer
{
	private static readonly Lazy<bool> Framework = new(LoadFramework);

	// kernc — консольный хост. Подключаем общий фреймворк только для приложений с Kestrel.
	private static bool LoadFramework()
	{
		var context = AssemblyLoadContext.GetLoadContext(typeof(KestrelServer).Assembly)!;
		var shared = new DirectoryInfo(RuntimeEnvironment.GetRuntimeDirectory()).Parent?.Parent;
		if (shared is null) return false;
		string root = Path.Combine(shared.FullName, "Microsoft.AspNetCore.App");
		if (!Directory.Exists(root)) return false;
		string? path = Directory.EnumerateDirectories(root)
			.Select(p => (Path: p, Version: Version.TryParse(Path.GetFileName(p), out var v) ? v : null))
			.Where(p => p.Version?.Major == Environment.Version.Major && p.Version.Minor == Environment.Version.Minor)
			.OrderByDescending(p => p.Version).FirstOrDefault().Path;
		if (path is null) return false;
		var files = Directory.EnumerateFiles(path, "*.dll")
			.ToDictionary(file => Path.GetFileNameWithoutExtension(file), StringComparer.OrdinalIgnoreCase);
		context.Resolving += (loader, name) =>
			name.Name is not null && files.TryGetValue(name.Name, out var file) ? loader.LoadFromAssemblyPath(file) : null;
		return true;
	}

	internal static Action Start(string host, int port, Func<KernCtx, bool> submit)
	{
		try
		{
			if (!Framework.Value)
				throw new KernPanic("backend: для Kestrel нужен установленный ASP.NET Core Runtime 11");
			return Launch(host, port, submit);
		}
		catch (Exception error) when (error is not KernPanic)
		{
			throw new KernPanic($"backend: не удалось запустить Kestrel на {host}:{port}: {error.Message}", error);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Action Launch(string host, int port, Func<KernCtx, bool> submit)
	{
		var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
		builder.Logging.ClearProviders();
		builder.WebHost.UseKestrelCore().ConfigureKestrel(options =>
		{
			// Обработчики и запись ответа синхронны на выделенном потоке интерпретатора.
			options.AllowSynchronousIO = true;
			if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) options.ListenLocalhost(port);
			else if (host is "*" or "+") options.ListenAnyIP(port);
			else options.Listen(IPAddress.Parse(host), port);
		});
		var app = builder.Build();
		try
		{
			app.UseWebSockets();
			app.Run(async context =>
			{
				var request = context.Request;
				var response = context.Response;
				bool upgrade = context.WebSockets.IsWebSocketRequest;
				string body = "";
				if (!upgrade)
				{
					using var reader = new StreamReader(request.Body, leaveOpen: true);
					body = await reader.ReadToEndAsync(context.RequestAborted);
				}

				var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
				void Done() => finished.TrySetResult();
				var exchange = new HttpExchange(request.Method, request.Path.ToUriComponent(),
					context.Connection.RemoteIpAddress?.ToString() ?? "", upgrade,
					key => request.Query.TryGetValue(key, out var value) ? value.ToString() : null,
					key => request.Headers.TryGetValue(key, out var value) ? value.ToString() : null,
					key => request.Cookies[key],
					() => context.WebSockets.AcceptWebSocketAsync(), response.Body,
					(status, type, length) =>
					{
						response.StatusCode = status;
						response.ContentType = type;
						response.ContentLength = length;
					},
					(key, value) => response.Headers[key] = value,
					value => response.Headers.Append("Set-Cookie", value), Done, Done);
				if (!submit(new KernCtx(exchange, body)))
				{
					response.StatusCode = 503;
					return;
				}

				await finished.Task;
			});
			app.StartAsync().GetAwaiter().GetResult();
		}
		catch
		{
			app.DisposeAsync().AsTask().GetAwaiter().GetResult();
			throw;
		}

		return () =>
		{
			using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
			try { app.StopAsync(timeout.Token).GetAwaiter().GetResult(); }
			finally { app.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
		};
	}
}
