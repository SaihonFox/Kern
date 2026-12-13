using System.Text.Json.Nodes;
using Kern.Bytecode;
using Kern.Lib.Backend.Routing;

namespace Kern.Lib.Backend.OpenApi;

/// <summary>Схемы параметров, тела и ответа по тем же сигнатурам, что использует привязка контроллеров.</summary>
internal sealed class ControllerSchemas
{
	private readonly Dictionary<(KbcModule, string), string> _keys = [];
	public JsonObject Components { get; } = [];

	public void Describe(JsonObject operation, RouteEntry route, ControllerRoute controller)
	{
		var method = controller.Method;
		var module = controller.Module;
		operation["tags"] = new JsonArray(controller.Owner.Name);
		operation["summary"] = controller.Owner.Name + "." + method.Name;
		var parameters = operation["parameters"]!.AsArray();
		var responses = new JsonObject();
		operation["responses"] = responses;
		for (int i = 1; i < method.ParamCount; i++)
		{
			string name = i <= controller.Names.Length ? controller.Names[i - 1] : $"arg{i - 1}";
			var raw = method.ParamTypes[i];
			var sig = raw is TypeSig.NullableSig optional ? optional.Inner : raw;
			if (KernApp.IsNativeType(sig, "ctx") || KernApp.IsNativeType(sig, "session") || KernApp.IsNativeType(sig, "claims"))
				continue;

			responses["400"] = Response("Некорректный запрос");
			var path = parameters.FirstOrDefault(p => p!["name"]!.GetValue<string>() == name);
			if (sig is TypeSig.PrimSig { Kind: not PrimKind.Object })
			{
				if (path is not null)
					path["schema"] = Schema(module, sig);
				else
					parameters.Add(new JsonObject
					{
						["name"] = name,
						["in"] = "query",
						["required"] = raw is not TypeSig.NullableSig,
						["schema"] = Schema(module, sig)
					});
			}
			else
			{
				operation["requestBody"] = new JsonObject
				{
					["required"] = raw is not TypeSig.NullableSig,
					["content"] = Content("application/json", Schema(module, sig))
				};
			}
		}

		if (route.Extra.Count != 0)
		{
			Components["securitySchemes"] ??= new JsonObject
			{
				["bearerAuth"] = new JsonObject { ["type"] = "http", ["scheme"] = "bearer" }
			};
			operation["security"] = new JsonArray(new JsonObject { ["bearerAuth"] = new JsonArray() });
			responses["401"] = Response("Требуется авторизация");
			if (controller.Roles.Count > 0)
			{
				var roles = new JsonArray();
				foreach (string role in controller.Roles)
					roles.Add(role);
				operation["x-kern-roles"] = roles;
				responses["403"] = Response("Доступ запрещён");
			}
		}

		var result = method.ReturnType;
		while (result is TypeSig.NamedSig { Args.Length: > 0 } wrapper &&
			(KernApp.IsNativeType(wrapper, "task") || KernApp.IsNativeType(wrapper, "result")))
		{
			if (KernApp.IsNativeType(wrapper, "result"))
				responses["400"] = Response("Ошибка запроса");
			result = wrapper.Args[0];
		}
		if (result is TypeSig.NullableSig nullable)
		{
			responses["404"] = Response("Не найдено");
			result = nullable.Inner;
		}
		if (KernApp.IsNativeType(result, "res"))
			responses["default"] = Response("Ответ обработчика");
		else if (result == TypeSig.Void)
			responses["204"] = Response("Нет содержимого");
		else
		{
			var ok = Response("OK");
			ok["content"] = Content(result == TypeSig.Str ? "text/plain" : "application/json", Schema(module, result));
			responses["200"] = ok;
		}
	}

	private static JsonObject Response(string description) => new() { ["description"] = description };
	private static JsonObject Content(string mime, JsonObject schema) => new()
	{
		[mime] = new JsonObject { ["schema"] = schema }
	};

	private JsonObject Schema(KbcModule module, TypeSig sig, int depth = 0)
	{
		if (depth > 48)
			return [];
		if (sig is TypeSig.NullableSig opt)
			return new JsonObject { ["anyOf"] = new JsonArray(Schema(module, opt.Inner, depth + 1), Kind("null")) };
		if (sig is TypeSig.PrimSig primitive)
			return primitive.Kind switch
			{
				PrimKind.Char or PrimKind.Str => Kind("string"),
				PrimKind.Bool => Kind("boolean"),
				>= PrimKind.I8 and <= PrimKind.U64 => Kind("integer"),
				PrimKind.F16 or PrimKind.F32 or PrimKind.F64 => Kind("number"),
				_ => []
			};
		if (sig is not TypeSig.NamedSig named)
			return [];
		if (named.Args.Length == 1 && (KernApp.IsNativeType(sig, "list") || KernApp.IsNativeType(sig, "array")))
			return new JsonObject { ["type"] = "array", ["items"] = Schema(module, named.Args[0], depth + 1) };
		if (named.Args.Length == 2 && KernApp.IsNativeType(sig, "dict"))
			return new JsonObject { ["type"] = "object", ["additionalProperties"] = Schema(module, named.Args[1], depth + 1) };

		var type = module.TypePool.FirstOrDefault(t => t.FullName == named.FullName);
		if (type is null)
			return [];
		if (!_keys.TryGetValue((module, named.Canonical), out string? key))
		{
			var schemas = (Components["schemas"] ??= new JsonObject()).AsObject();
			var prefix = string.Concat(type.Name.Select(c => char.IsAsciiLetterOrDigit(c) || c == '_' ? c : '_'));
			key = prefix;
			for (int i = 2; schemas.ContainsKey(key); i++)
				key = prefix + "_" + i;

			// Регистрируем ссылку до обхода полей, чтобы рекурсивный тип ссылался на себя.
			_keys.Add((module, named.Canonical), key);
			var properties = new JsonObject();
			schemas[key] = new JsonObject { ["type"] = "object", ["properties"] = properties };
			foreach (var field in type.Fields)
			{
				if (field.Flags.HasFlag(MemberFlags.Static) || field.Name.StartsWith("$slot", StringComparison.Ordinal))
					continue;
				var fieldType = field.Type is TypeSig.ParamSig p && (uint)p.Index < named.Args.Length ? named.Args[p.Index] : field.Type;
				properties[field.Name] = Schema(module, fieldType, depth + 1);
			}
		}

		return new JsonObject { ["$ref"] = "#/components/schemas/" + key };
	}

	private static JsonObject Kind(string name) => new() { ["type"] = name };
}
