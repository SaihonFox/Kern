using System.Net;
using System.Net.WebSockets;
using System.Text;
using Xunit;

namespace Kern.Tests.Features.Backend;

[Collection("timing")]
public sealed class KestrelTests
{
	[Fact]
	public async Task Kestrel_shares_routes_middleware_and_streaming()
	{
		using var server = BackendTestServer.Start(port => $$"""
			use kern.backend[app, ctx, res, middleware, sse, socket]
			use kern.backend.server.*

			fun main {
				app a({{port}})
				a.use_kestrel()
				a.use(middleware.cors())
				a.ws("/echo", fun(socket s, str text) { s.send(text) })
				a.sse("/events", fun(sse s) { s.send("hello", "world"); s.close() })
				a.get("/health", fun(ctx c) -> res res.text("ok"))
				a.post("/echo/{id}", fun(ctx c) -> res res.text(c.param("id")! + c.query("q")! + c.body))
				a.get("/stream", fun(ctx c) -> res res.stream("text/plain", fun(res_writer w) {
					w.write("a")
					w.write("b")
				}))
				a.get("/stop", fun(ctx c) -> res { a.stop(); res.text("bye") })
				_ = a.serve()
			}
			""");
		using var client = server.CreateClient();
		var token = TestContext.Current.CancellationToken;
		using var body = new StringContent("привет");
		using var result = await client.PostAsync("/echo/a?q=b", body, token);
		Assert.Equal(HttpStatusCode.OK, result.StatusCode);
		Assert.Equal("*", result.Headers.GetValues("Access-Control-Allow-Origin").Single());
		Assert.Equal("abпривет", await result.Content.ReadAsStringAsync(token));
		Assert.Equal("ab", await client.GetStringAsync("/stream", token));
		Assert.Contains("data: world", await client.GetStringAsync("/events", token));
		using var socket = new ClientWebSocket();
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
		deadline.CancelAfter(TimeSpan.FromSeconds(10));
		await socket.ConnectAsync(new Uri($"ws://localhost:{server.Port}/echo"), deadline.Token);
		await socket.SendAsync("test"u8.ToArray(), WebSocketMessageType.Text, true, deadline.Token);
		var buffer = new byte[16];
		var received = await socket.ReceiveAsync(buffer, deadline.Token);
		Assert.Equal("test", Encoding.UTF8.GetString(buffer, 0, received.Count));
		await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", deadline.Token);
	}
}
