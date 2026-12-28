#if !NETWASM || KERN_BROWSER
#if KERN_BROWSER
using System.Runtime.InteropServices.JavaScript;
#endif
using Kern.Binding.Resolution;
using Kern.Bytecode;
using Kern.Runtime.Core;
using Kern.Runtime.Json;
using Kern.Vm.Async;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Http;

/// <summary>Привязки браузерного fetch. CLI использует эту же таблицу при проверке профиля.</summary>
public static partial class BrowserHttp
{
#if KERN_BROWSER
	[JSImport("httpFetch", "kern")]
	private static partial Task<string> Fetch(int id, string method, string url, string body, bool hasBody);

	[JSImport("httpAbort", "kern")]
	private static partial void Abort(int id);
#else
	private static Task<string> Fetch(int id, string method, string url, string body, bool hasBody) =>
		throw new NotSupportedException();

	private static void Abort(int id) => throw new NotSupportedException();
#endif

	private static int _nextId;

	public static void Bind(NativeTable table)
	{
		table.Add("http|get|m|1|str", 1, (vm, args, _) => Start(vm, "GET", args[0].AsStr));
		table.Add("http|delete|m|1|str", 1, (vm, args, _) => Start(vm, "DELETE", args[0].AsStr));
		table.Add("http|put|m|1|str,str", 2, (vm, args, _) => Start(vm, "PUT", args[0].AsStr, args[1].AsStr));
		table.Add("http|post|m|1|str,str", 2, (vm, args, _) => Start(vm, "POST", args[0].AsStr, args[1].AsStr));
		table.Add("http|post_json|m|1|str,object", 2, (vm, args, _) =>
			Start(vm, "POST", args[0].AsStr, JsonApi.Serialize(args[1])));
		table.Add("http|request|m|1|str,str,str", 3, (vm, args, _) =>
			Start(vm, args[0].AsStr, args[1].AsStr, args[2].AsStr));
		table.Add("http_reply|status|g|1|http_reply", 1, (_, args, _) =>
			KValue.I32(HttpReplyApi.Status((KNativeBox)args[0].Ref!)));
		table.Add("http_reply|body|g|1|http_reply", 1, (_, args, _) =>
			KValue.Str(HttpReplyApi.Body((KNativeBox)args[0].Ref!)));
		table.Add("http_reply|headers|g|1|http_reply", 1, (_, args, _) =>
			HttpReplyApi.Headers((KNativeBox)args[0].Ref!));
		table.Add("http_reply|header|m|1|http_reply,str", 2, (_, args, _) =>
			HttpReplyApi.Header((KNativeBox)args[0].Ref!, args[1].AsStr) is string value ? KValue.Str(value) : KValue.Nil);
	}

	private static KValue Start(Interpreter vm, string method, string url, string? body = null)
	{
		int id = ++_nextId;
		KTask task = null!;
		task = new KTask(() =>
		{
			if (task.TrySetCanceled())
				Abort(id);
		});
		_ = Send(vm, task, id, method, url, body);
		return KValue.Obj(task);
	}

	private static async Task Send(Interpreter vm, KTask task, int id, string method, string url, string? body)
	{
		using var pending = vm.Scheduler.BeginExternal();
		string response;
		try
		{
			response = await Fetch(id, method, url, body ?? "", body is not null);
		}
		catch (Exception error)
		{
			response = "0\nhttp: " + error.Message;
		}
		vm.Scheduler.EndExternal(() =>
		{
			if (!task.IsCompleted)
				task.Complete(Decode(vm, response));
		});
	}

	// Заголовки Fetch не могут содержать переводы строк. Тело после пустой строки произвольно.
	private static KValue Decode(Interpreter vm, string response)
	{
		int first = response.IndexOf('\n');
		int status = int.Parse(response.AsSpan(0, first));
		if (status == 0)
			return KernResults.Err(vm, vm.Types.Prim(PrimKind.Str), KValue.Str(response[(first + 1)..]));
		var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		int offset = first + 1;
		while (response[offset] != '\n')
		{
			int colon = response.IndexOf(':', offset);
			int end = response.IndexOf('\n', colon);
			headers[response[offset..colon]] = response[(colon + 1)..end];
			offset = end + 1;
		}
		string body = response[(offset + 1)..];
		if (status is < 200 or >= 300)
			return KernResults.Err(vm, vm.Types.Prim(PrimKind.Str), KValue.Str($"HTTP {status}: {body}"));
		var reply = new KernHttpReply(status, body, headers);
		var type = vm.Module.TypePool.FirstOrDefault(t => t.Name == "http_reply" && t.GenericParams.Count == 0);
		return KernResults.Ok(vm, type is null ? vm.Types.Prim(PrimKind.Object) : vm.Types.Named(type),
			KValue.Obj(new KNativeBox(reply)));
	}
}
#endif
