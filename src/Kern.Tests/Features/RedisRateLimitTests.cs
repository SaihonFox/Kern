using System.Globalization;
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

		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("http://localhost", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost:0", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost:70000", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost?db=1", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost#top", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost/abc", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://user@localhost", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://user:@localhost", "test", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost", "", 2, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost", "test", 0, 1));
		Assert.Throws<KernPanic>(() => MiddlewareApi.RateLimitRedis("redis://localhost", "test", 2, 0));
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
		using var connection = new TcpListenerLease(redis);
		string? previous = null;
		foreach (var (client, reply, status) in new[]
		{
			(a, ":0", HttpStatusCode.OK),
			(b, ":17", HttpStatusCode.TooManyRequests),
			(b, "-ERR unavailable", HttpStatusCode.ServiceUnavailable),
		})
		{
			var request = client.GetAsync("/limited/", token);
			var stream = await connection.Stream(token);
			string[] args = await ReadCommandAsync(stream, token);
			Assert.Equal(6, args.Length);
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
	public async Task Url_overload_authenticates_selects_database_and_shares_limit()
	{
		using var redis = new TcpListener(IPAddress.Loopback, 0);
		redis.Start();
		int port = ((IPEndPoint)redis.LocalEndpoint).Port;
		string prefix = "url-" + Guid.NewGuid().ToString("N");
		using var server = Start(port, prefix, $"redis://worker:p%40ss@127.0.0.1:{port}/3");
		using var client = server.CreateClient();
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		deadline.CancelAfter(TimeSpan.FromSeconds(15));
		var token = deadline.Token;

		var request = client.GetAsync("/limited/", token);
		using var connection = await redis.AcceptTcpClientAsync(token);
		using var stream = connection.GetStream();
		string[] auth = await ReadCommandAsync(stream, token);
		Assert.Equal(3, auth.Length);
		Assert.Equal("AUTH", auth[0]);
		Assert.Equal("worker", auth[1]);
		Assert.Equal("p@ss", auth[2]);
		await stream.WriteAsync(Encoding.ASCII.GetBytes("+OK\r\n"), token);
		string[] select = await ReadCommandAsync(stream, token);
		Assert.Equal(2, select.Length);
		Assert.Equal("SELECT", select[0]);
		Assert.Equal("3", select[1]);
		await stream.WriteAsync(Encoding.ASCII.GetBytes("+OK\r\n"), token);
		string[] eval = await ReadCommandAsync(stream, token);
		Assert.Equal(6, eval.Length);
		Assert.Equal("EVAL", eval[0]);
		Assert.Contains(prefix, eval[3]);
		await stream.WriteAsync(Encoding.ASCII.GetBytes(":0\r\n"), token);
		using var response = await request;
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task Failed_auth_returns_503()
	{
		using var redis = new TcpListener(IPAddress.Loopback, 0);
		redis.Start();
		int port = ((IPEndPoint)redis.LocalEndpoint).Port;
		using var server = Start(port, "auth-" + Guid.NewGuid().ToString("N"),
			$"redis://worker:wrong@127.0.0.1:{port}");
		using var client = server.CreateClient();
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		deadline.CancelAfter(TimeSpan.FromSeconds(15));
		var token = deadline.Token;

		var request = client.GetAsync("/limited/", token);
		using var connection = await redis.AcceptTcpClientAsync(token);
		using var stream = connection.GetStream();
		string[] auth = await ReadCommandAsync(stream, token);
		Assert.Equal("AUTH", auth[0]);
		await stream.WriteAsync(Encoding.ASCII.GetBytes("-WRONGPASS invalid password\r\n"), token);
		using var response = await request;
		Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
	}

	[Fact]
	public async Task Rediss_uses_tls_and_returns_503_on_handshake_failure()
	{
		using var redis = new TcpListener(IPAddress.Loopback, 0);
		redis.Start();
		int port = ((IPEndPoint)redis.LocalEndpoint).Port;
		using var server = Start(port, "tls-" + Guid.NewGuid().ToString("N"), $"rediss://127.0.0.1:{port}");
		using var client = server.CreateClient();
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		deadline.CancelAfter(TimeSpan.FromSeconds(15));
		var token = deadline.Token;

		var request = client.GetAsync("/limited/", token);
		using var connection = await redis.AcceptTcpClientAsync(token);
		using var stream = connection.GetStream();
		byte[] first = new byte[1];
		Assert.Equal(1, await stream.ReadAsync(first, token));
		Assert.Equal(0x16, first[0]);
		connection.Close();
		using var response = await request;
		Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
	}

	[Fact]
	public async Task Real_redis_enforces_one_shared_window_when_configured()
	{
		int port = RedisBackendTests.Port;
		string prefix = "integration-" + Guid.NewGuid().ToString("N");
		using var first = Start(port, prefix, seconds: 2);
		using var second = Start(port, prefix, seconds: 2);
		using var a = first.CreateClient();
		using var b = second.CreateClient();
		var token = TestContext.Current.CancellationToken;
		using var allowed = await a.GetAsync("/limited/", token);
		using var rejected = await b.GetAsync("/limited/", token);
		Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
		Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
		Assert.NotNull(rejected.Headers.RetryAfter);
		await Task.Delay(2100, token);
		using var renewed = await b.GetAsync("/limited/", token);
		Assert.Equal(HttpStatusCode.OK, renewed.StatusCode);
	}

	private static BackendTestServer Start(int redisPort, string prefix, string? redisUrl = null, int seconds = 60)
	{
		string limit = redisUrl is null
			? $$"""middleware.rate_limit_redis("127.0.0.1", {{redisPort}}, "{{prefix}}", 1, {{seconds}})"""
			: $$"""middleware.rate_limit_redis("{{redisUrl}}", "{{prefix}}", 1, {{seconds}})""";
		return BackendTestServer.Start(port => $$"""
			use kern.backend[app, ctx, res, middleware]
			use kern.backend.server.*

			fun main {
				app a({{port}})
				a.use_kestrel()
				a.get("/health", fun(ctx c) -> res res.text("ok"))
				var group = a.group("/limited")
				group.use({{limit}})
				group.get("/", fun(ctx c) -> res res.text("ok"))
				a.get("/stop", fun(ctx c) -> res { a.stop(); res.text("bye") })
				_ = a.serve()
			}
			""");
	}

	private sealed class TcpListenerLease(TcpListener listener) : IDisposable
	{
		private TcpClient? _client;
		public async Task<Stream> Stream(CancellationToken token) =>
			(_client ??= await listener.AcceptTcpClientAsync(token)).GetStream();
		public void Dispose() => _client?.Dispose();
	}

	[Fact]
	public async Task Lost_reply_is_not_retried_and_next_request_reconnects()
	{
		using var redis = new TcpListener(IPAddress.Loopback, 0);
		redis.Start();
		using var server = Start(((IPEndPoint)redis.LocalEndpoint).Port, "disconnect");
		using var client = server.CreateClient();
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		timeout.CancelAfter(TimeSpan.FromSeconds(10));
		var token = timeout.Token;
		var lost = client.GetAsync("/limited/", token);
		using (var connection = await redis.AcceptTcpClientAsync(token))
			Assert.Equal("EVAL", (await ReadCommandAsync(connection.GetStream(), token))[0]);
		using var failure = await lost;
		Assert.Equal(HttpStatusCode.ServiceUnavailable, failure.StatusCode);
		Assert.False(redis.Pending());
		var next = client.GetAsync("/limited/", token);
		using var restored = await redis.AcceptTcpClientAsync(token);
		Assert.Equal("EVAL", (await ReadCommandAsync(restored.GetStream(), token))[0]);
		await restored.GetStream().WriteAsync(":0\r\n"u8.ToArray(), token);
		using var success = await next;
		Assert.Equal(HttpStatusCode.OK, success.StatusCode);
	}

	private static async Task<string[]> ReadCommandAsync(Stream stream, CancellationToken token)
	{
		string header = await ReadLineAsync(stream, token);
		Assert.StartsWith("*", header);
		int count = int.Parse(header[1..], CultureInfo.InvariantCulture);
		var args = new string[count];
		for (int i = 0; i < count; i++)
		{
			string length = await ReadLineAsync(stream, token);
			Assert.StartsWith("$", length);
			int bytes = int.Parse(length[1..], CultureInfo.InvariantCulture);
			byte[] value = new byte[bytes];
			await stream.ReadExactlyAsync(value, token);
			Assert.Empty(await ReadLineAsync(stream, token));
			args[i] = Encoding.UTF8.GetString(value);
		}
		return args;
	}

	private static async Task<string> ReadLineAsync(Stream stream, CancellationToken token)
	{
		byte[] item = new byte[1];
		var line = new StringBuilder();
		while (line.Length < 4096)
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
}
