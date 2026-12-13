using System.Net;
using System.Text.Json;
using Kern.Binding.Attributes;
using Kern.Lib.Backend.Http;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Lib.Backend.Routing;

public static partial class AppOpenApiApi
{
	private const string SwaggerAssets = "https://cdn.jsdelivr.net/npm/swagger-ui-dist@5";

	/// <summary>Страница Swagger UI для /openapi.json. Браузер загружает ресурсы с jsDelivr.</summary>
	[KernMember]
	[KernName("swagger_ui")]
	public static void SwaggerUi(KNativeBox self, string path) => SwaggerUi(self, path, "/openapi.json");

	/// <summary>Страница Swagger UI для указанного документа OpenAPI.</summary>
	[KernMember]
	[KernName("swagger_ui")]
	public static void SwaggerUi(KNativeBox self, string path, string jsonPath) => SwaggerUi(self, path, jsonPath, SwaggerAssets);

	/// <summary>Укажите каталог swagger-ui-dist своего сайта для работы без CDN.</summary>
	[KernMember]
	[KernName("swagger_ui")]
	public static void SwaggerUi(KNativeBox self, string path, string jsonPath, string assets)
	{
		if (string.IsNullOrWhiteSpace(jsonPath) || string.IsNullOrWhiteSpace(assets))
			throw new KernPanic("app.swagger_ui: нужны пути к документу и ресурсам Swagger UI");
		var app = KernApp.Unwrap(self);
		string root = WebUtility.HtmlEncode(assets.TrimEnd('/'));
		string html = $$"""
			<!doctype html>
			<html lang="ru">
			<head>
			  <meta charset="utf-8">
			  <meta name="viewport" content="width=device-width, initial-scale=1">
			  <title>Swagger UI</title>
			  <link rel="stylesheet" href="{{root}}/swagger-ui.css">
			</head>
			<body>
			  <div id="swagger-ui"></div>
			  <script src="{{root}}/swagger-ui-bundle.js"></script>
			  <script>
			    SwaggerUIBundle({
			      url: {{JsonSerializer.Serialize(jsonPath)}},
			      dom_id: "#swagger-ui",
			      deepLinking: true,
			      validatorUrl: null,
			      queryConfigEnabled: false
			    });
			  </script>
			</body>
			</html>
			""";
		app.MarkOpenApiRoute(app.AddHttp("GET", path, _ => KernRes.Make(200, html, "text/html; charset=utf-8")));
	}
}
