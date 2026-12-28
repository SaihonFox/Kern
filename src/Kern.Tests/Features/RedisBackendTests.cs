using System.Net;
using System.Security.Cryptography.X509Certificates;
using Kern.Lib.Backend.Middleware;
using Kern.Lib.Backend.Realtime;
using Kern.Lib.Backend.Redis;
using Kern.Tests.Features.Backend;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class RedisBackendTests
{
	internal static int Port => int.Parse(Setting("KERN_TEST_REDIS_PORT"));

	private static string Setting(string name)
	{
		string? value = Environment.GetEnvironmentVariable(name);
		Assert.SkipWhen(string.IsNullOrEmpty(value), $"Не задана переменная {name}");
		return value!;
	}

	private static BackendTestServer Start(int redis, string prefix) => BackendTestServer.Start(port => $$"""
		use kern.backend[app, ctx, res, middleware, sse, session]
		use kern.backend.server.*
		fun main {
			app a({{port}})
			a.use_kestrel()
			a.sse_history_redis("redis://127.0.0.1:{{redis}}", "{{prefix}}")
			a.get("/health", fun(ctx c) -> res res.text("ok"))
			var g = a.group("/session")
			g.use(middleware.sessions_redis("redis://127.0.0.1:{{redis}}", "{{prefix}}", 2))
			g.get("/write", fun(ctx c) -> res {
				c.session!.set("ключ", c.query("v") ?: "первый")
				res.text(c.session!.id)
			})
			g.get("/read", fun(ctx c) -> res res.text(c.session!.get("ключ") ?: "empty"))
			g.get("/clear", fun(ctx c) -> res { c.session!.clear(); res.text(c.session!.id) })
			g.get("/end", fun(ctx c) -> res { c.session!.destroy(); res.text("bye") })
			a.sse("/events", fun(sse s) { s.send("open", "привет"); s.close() })
			a.get("/publish", fun(ctx c) -> res {
				_ = a.sse_broadcast("/events", "news", "данные")
				res.text("ok")
			})
			a.get("/stop", fun(ctx c) -> res { a.stop(); res.text("bye") })
			_ = a.serve()
		}
		""");

	[Fact]
	public void Rejects_invalid_session_configuration()
	{
		Assert.Throws<KernPanic>(() => MiddlewareApi.SessionsRedis("redis://localhost", "test", 0));
		Assert.Throws<KernPanic>(() => MiddlewareApi.SessionsRedis("redis://localhost", "", 60));
		Assert.Throws<KernPanic>(() => MiddlewareApi.SessionsRedis("https://localhost", "test", 60));
	}

	[Fact]
	public async Task Sessions_follow_cookie_across_servers()
	{
		string prefix = Guid.NewGuid().ToString("N");
		using var first = Start(Port, prefix);
		using var second = Start(Port, prefix);
		using var a = first.CreateClient();
		using var b = second.CreateClient();
		var token = TestContext.Current.CancellationToken;
		string id = await a.GetStringAsync("/session/write", token);
		a.DefaultRequestHeaders.Add("Cookie", "kern_sid=" + id);
		b.DefaultRequestHeaders.Add("Cookie", "kern_sid=" + id);
		Assert.Equal("первый", await b.GetStringAsync("/session/read", token));
		Assert.Equal(id, await b.GetStringAsync("/session/write?v=second", token));
		Assert.Equal("second", await a.GetStringAsync("/session/read", token));
		Assert.Equal(id, await a.GetStringAsync("/session/clear", token));
		Assert.Equal("empty", await b.GetStringAsync("/session/read", token));
		Assert.Equal(id, await b.GetStringAsync("/session/write", token));
		using var end = await a.GetAsync("/session/end", token);
		Assert.Contains("Max-Age=0", Assert.Single(end.Headers.GetValues("Set-Cookie")));
		Assert.Equal("empty", await b.GetStringAsync("/session/read", token));
		string next = await b.GetStringAsync("/session/write", token);
		Assert.NotEqual(id, next);
		a.DefaultRequestHeaders.Remove("Cookie");
		a.DefaultRequestHeaders.Add("Cookie", "kern_sid=" + next);
		await Task.Delay(2100, token);
		Assert.Equal("empty", await a.GetStringAsync("/session/read", token));
	}

	[Fact]
	public async Task Replay_on_another_server_starts_after_last_event()
	{
		string prefix = Guid.NewGuid().ToString("N");
		using var first = Start(Port, prefix);
		using var second = Start(Port, prefix);
		using var a = first.CreateClient();
		using var b = second.CreateClient();
		var token = TestContext.Current.CancellationToken;
		Assert.Contains("id: 1\n", await a.GetStringAsync("/events", token));
		await a.GetStringAsync("/publish", token);
		b.DefaultRequestHeaders.Add("Last-Event-ID", "1");
		string replay = await b.GetStringAsync("/events", token);
		Assert.DoesNotContain("id: 1\n", replay);
		Assert.Contains("id: 2\nevent: news\ndata: данные\n\nid: 3\nevent: open\ndata: привет", replay);
	}

	[Fact]
	public void Shared_state_merges_changes_and_limits_history()
	{
		var endpoint = new RedisEndpoint("127.0.0.1", Port);
		string prefix = Guid.NewGuid().ToString("N");
		var store = new RedisSessions(endpoint, prefix, 30);
		var one = store.GetOrCreate(null, out _);
		var two = store.GetOrCreate(one.Id, out _);
		one.Set("a", "текст\r\n" + new string('я', 8192));
		two.Set("b", "");
		store.Finish(one);
		store.Finish(two);
		var merged = store.GetOrCreate(one.Id, out _);
		var isolated = new RedisSessions(endpoint, prefix + "-other", 30);
		Assert.NotEqual(one.Id, isolated.GetOrCreate(one.Id, out _).Id);
		Assert.Equal(one.Get("a"), merged.Get("a"));
		Assert.Equal("", merged.Get("b"));
		merged.Destroy();
		store.Finish(merged);
		Assert.Throws<RedisFailure>(() => store.Finish(two));
		Assert.NotEqual(one.Id, store.GetOrCreate(one.Id, out _).Id);

		var hub = new SseHub(endpoint, prefix);
		try
		{
			for (int i = 1; i <= 258; i++) Assert.Equal(i, hub.Next("e", "x\ny"));
			var replay = hub.After(0);
			Assert.Equal(256, replay.Count);
			Assert.Equal(3, replay[0].Id);
			Assert.Equal(258, hub.LastId);
			Assert.Empty(hub.After(258));
		}
		finally { RedisPool.Integer(endpoint, "DEL", prefix); }
	}

	[Fact]
	public void Authentication_database_tls_and_pool_isolation()
	{
		string password = Setting("KERN_TEST_REDIS_PASSWORD");
		int port = int.Parse(Setting("KERN_TEST_REDIS_AUTH_PORT"));
		int tls = int.Parse(Setting("KERN_TEST_REDIS_TLS_PORT"));
		using var root = X509CertificateLoader.LoadCertificateFromFile(Setting("KERN_TEST_REDIS_CA"));
		var basic = RedisEndpoint.Parse($"redis://:{Uri.EscapeDataString(password)}@127.0.0.1:{port}", "test");
		var acl = basic with { Username = "kern" };
		var db = acl with { Database = 2 };
		var secure = db with { Port = tls, Tls = true, TrustedRoot = root };
		long Client(RedisEndpoint ep) => RedisPool.Integer(ep, "CLIENT", "ID");
		long first = Client(basic);
		Assert.Equal(first, Client(basic));
		Assert.NotEqual(first, Client(acl));
		Assert.NotEqual(Client(acl), Client(db));
		Assert.Throws<RedisFailure>(() => Client(acl with { Password = "incorrect" }));
		Assert.Throws<RedisFailure>(() => Client(secure with { TrustedRoot = null }));
		Assert.Equal(Client(secure), Client(secure));
		string key = Guid.NewGuid().ToString("N");
		Assert.Equal(1, RedisPool.Integer(secure, "EVAL", "redis.call('SET',KEYS[1],'ok','EX',30); return 1", "1", key));
		Assert.Equal(1, RedisPool.Integer(db, "EXISTS", key));
		Assert.Equal(0, RedisPool.Integer(acl, "EXISTS", key));
	}

	[Fact]
	public async Task Storage_outage_returns_503_before_opening_stream_or_session()
	{
		using var reserved = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
			System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
		reserved.Bind(new IPEndPoint(IPAddress.Loopback, 0));
		using var server = Start(((IPEndPoint)reserved.LocalEndPoint!).Port, "offline");
		using var client = server.CreateClient();
		foreach (string path in new[] { "/session/read", "/events" })
		{
			using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
			Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
		}
	}
}
