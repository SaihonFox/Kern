using System.Text.Json;
using Xunit;

namespace Kern.Tests.Features.Backend;

[Collection("timing")]
public sealed class ControllerOpenApiTests
{
	[Fact]
	public async Task Swagger_and_controller_schemas_use_registered_routes()
	{
		using var server = BackendTestServer.Start(port => $$"""
			use kern.backend.server.*

			unit item(str name, list<i32> values)
			#[controller("/items")]
			type api {
				#[get("/{id}")]
				fun show(i32 id, str? query, ctx request) -> str? query

				#[roles("admin")]
				#[post("/")]
				fun create(item dto) -> item dto
			}

			fun main {
				app a({{port}})
				a.openapi("/schema.json")
				a.swagger_ui("/swagger", "/schema.json", "/assets")
				a.openapi_ui("/docs", "/schema.json")
				a.scan_controllers()
				a.get("/health", fun (ctx c) -> res res.text("ok"))
				a.get("/stop", fun (ctx c) -> res { a.stop(); res.text("bye") })
				_ = a.serve()
			}
			""");
		using var client = server.CreateClient();
		var token = TestContext.Current.CancellationToken;
		string html = await client.GetStringAsync("/swagger", token);
		Assert.Contains("/assets/swagger-ui-bundle.js", html);
		Assert.Contains("SwaggerUIBundle(", html);
		Assert.Contains("/schema.json", html);
		Assert.DoesNotContain("jsdelivr", html);
		using var document = JsonDocument.Parse(await client.GetStringAsync("/schema.json", token));
		var root = document.RootElement;
		var paths = root.GetProperty("paths");
		Assert.False(paths.TryGetProperty("/swagger", out _));
		Assert.False(paths.TryGetProperty("/docs", out _));
		var get = paths.GetProperty("/items/{id}").GetProperty("get");
		var parameters = get.GetProperty("parameters");
		Assert.Equal(2, parameters.GetArrayLength());
		Assert.Equal("integer", parameters[0].GetProperty("schema").GetProperty("type").GetString());
		Assert.Equal("query", parameters[1].GetProperty("in").GetString());
		Assert.False(parameters[1].GetProperty("required").GetBoolean());
		Assert.True(get.GetProperty("responses").TryGetProperty("404", out _));

		var post = paths.GetProperty("/items").GetProperty("post");
		Assert.Equal("admin", post.GetProperty("x-kern-roles")[0].GetString());
		Assert.True(post.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
		var body = post.GetProperty("requestBody").GetProperty("content").GetProperty("application/json");
		Assert.Equal("#/components/schemas/item", body.GetProperty("schema").GetProperty("$ref").GetString());
		var fields = root.GetProperty("components").GetProperty("schemas").GetProperty("item").GetProperty("properties");
		Assert.Equal("string", fields.GetProperty("name").GetProperty("type").GetString());
		Assert.Equal("integer", fields.GetProperty("values").GetProperty("items").GetProperty("type").GetString());
	}
}
