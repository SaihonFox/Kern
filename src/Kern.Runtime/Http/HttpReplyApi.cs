using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Http;

/// <summary>Ответ HTTP-запроса (spec round 5).</summary>
[KernType("http_reply")]
public sealed class KernHttpReply(int status, string body, IReadOnlyDictionary<string, string> headers)
{
	public int Status { get; } = status;

	public string Body { get; } = body;

	public IReadOnlyDictionary<string, string> Headers { get; } = headers;

	public string? Header(string name) =>
		Headers.TryGetValue(name, out string? value) ? value : null;
}

/// <summary>Члены <c>http_reply</c>.</summary>
[KernType("http_reply")]
public static class HttpReplyApi
{
	[KernProperty]
	public static int Status(KNativeBox self) => Require(self).Status;

	[KernProperty]
	public static string Body(KNativeBox self) => Require(self).Body;

	/// <summary><c>header(name) -&gt; str?</c>: значение заголовка без учёта регистра.</summary>
	[KernMember]
	public static string? Header(KNativeBox self, string name) => Require(self).Header(name);

	/// <summary><c>headers</c>: все заголовки ответа.</summary>
	[KernProperty]
	public static KValue Headers(KNativeBox self)
	{
		var dict = new Kern.Vm.Values.KDict(
			null,
			null);
		foreach (var (name, value) in Require(self).Headers)
			dict.Set(KValue.Str(name), KValue.Str(value));
		return KValue.Obj(dict);
	}

	private static KernHttpReply Require(KNativeBox self) => self.Value switch
	{
		KernHttpReply reply => reply,
		_ => throw new KernPanic($"http_reply: ожидался ответ, получено {self.Value.GetType().Name}"),
	};
}
