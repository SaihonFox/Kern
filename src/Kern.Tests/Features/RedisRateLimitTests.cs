using System.Net;
using System.Net.Sockets;
using System.Text;
using Kern.Lib.Backend.Middleware;
using Kern.Tests.Features.Backend;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class RedisRateLimitTests
{
	[Fact]
	public void Rejects_bad_configuration()
	{
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("localhost", 0, "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("localhost", 6379, "", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("localhost", 6379, "test", 0, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("localhost", 6379, "test", 2, -1));
	}

	[Fact]
	public async Task Servers_share_a_key_and_reject_redis_errors()
	{
		using var redis = new TcpListener(IPAddress.Loopback, 0);
		redis.Start();
		int port = ((IPEndPoint)redis.LocalEndpoint).Port;
		using var first = Start(port, "лимит");
		using var second = Start(port, "лимит");
		using var a = first.CreateClient();
		using var b = second.CreateClient();
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		deadline.CancelAfter(TimeSpan.FromSeconds(15));
		var token = deadline.Token;
		string? previous = null;
		foreach (var (client, reply, status) in new[]
		{
			(a, ":0", HttpStatusCode.OK),
			(b, ":17", HttpStatusCode.TooManyRequests),
			(b, "-ERR unavailable", HttpStatusCode.ServiceUnavailable),
		})
		{
			var request = client.GetAsync("/limited/", token);
			using var connection = await redis.AcceptTcpClientAsync(token);
			using var stream = connection.GetStream();
			async Task<string> Header()
			{
				byte[] item = new byte[1];
				var line = new StringBuilder();
				while (line.Length < 16)
				{
					await stream.ReadExactlyAsync(item, token);
					if (item[0] == '\r')
					{
						await stream.ReadExactlyAsync(item, token);
						Assert.Equal((byte)'\n', item[0]);
						return line.ToString();
					}
					line.Append((char)item[0]);
				}
				throw new InvalidDataException();
			}
			Assert.Equal("*6", await Header());
			var args = new List<string>();
			for (int i = 0; i < 6; i++)
			{
				string length = await Header();
				Assert.StartsWith("$", length);
				int bytes = int.Parse(length[1..], System.Globalization.CultureInfo.InvariantCulture);
				byte[] value = new byte[bytes];
				await stream.ReadExactlyAsync(value, token);
				Assert.Empty(await Header());
				args.Add(Encoding.UTF8.GetString(value));
			}
			Assert.Equal("EVAL", args[0]);
			Assert.Contains("'INCR'", args[1]);
			Assert.Contains("'EXPIRE'", args[1]);
			Assert.Equal("1", args[2]);
			Assert.Contains("лимит", args[3]);
			Assert.Equal(previous ??= args[3], args[3]);
			Assert.Equal("1", args[4]);
			Assert.Equal("60", args[5]);
			await stream.WriteAsync(Encoding.ASCII.GetBytes(reply + "\r\n"), token);
			using var response = await request;
			Assert.Equal(status, response.StatusCode);
			if (status == HttpStatusCode.TooManyRequests)
				Assert.Equal(TimeSpan.FromSeconds(17), response.Headers.RetryAfter?.Delta);
		}
	}

	[Fact]
	public async Task Real_redis_enforces_one_shared_window_when_configured()
	{
		if (!int.TryParse(Environment.GetEnvironmentVariable("KERN_TEST_REDIS_PORT"), out int port)) return;
		string prefix = "integration-" + Guid.NewGuid().ToString("N");
		using var first = Start(port, prefix);
		using var second = Start(port, prefix);
		using var a = first.CreateClient();
		using var b = second.CreateClient();
		var token = TestContext.Current.CancellationToken;
		using var allowed = await a.GetAsync("/limited/", token);
		using var rejected = await b.GetAsync("/limited/", token);
		Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
		Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
	}

	private static BackendTestServer Start(int redisPort, string prefix) => BackendTestServer.Start(port => $$"""
		use kern.backend[app, ctx, res, middleware]
		use kern.backend.server.*

		fun main {
			app a({{port}})
			a.get("/health", fun(ctx c) -> res res.text("ok"))
			var group = a.group("/limited")
			group.use(middleware.rate_limit_redis("127.0.0.1", {{redisPort}}, "{{prefix}}", 1, 60))
			group.get("/", fun(ctx c) -> res res.text("ok"))
			a.get("/stop", fun(ctx c) -> res { a.stop(); res.text("bye") })
			_ = a.serve()
		}
		""");
}
