using System.Net;
using System.Net.WebSockets;

namespace Kern.Lib.Backend.Http;

/// <summary>Один запрос и запись ответа независимо от выбранного HTTP-сервера.</summary>
internal sealed record HttpExchange(
	string Method, string Path, string Ip, bool IsWebSocket,
	Func<string, string?> Query, Func<string, string?> Header, Func<string, string?> Cookie,
	Func<Task<WebSocket>> Upgrade, Stream OutputStream,
	Action<int, string, long?> Begin, Action<string, string> SetHeader, Action<string> AddCookie,
	Action Close, Action SocketClosed)
{
	internal static HttpExchange FromListener(HttpListenerContext context)
	{
		var request = context.Request;
		var response = context.Response;
		return new(request.HttpMethod, request.Url?.AbsolutePath ?? "/",
			request.RemoteEndPoint?.Address.ToString() ?? "", request.IsWebSocketRequest,
			name => request.QueryString[name], name => request.Headers[name],
			name => request.Cookies[name] is { } cookie ? Uri.UnescapeDataString(cookie.Value) : null,
			async () => (await context.AcceptWebSocketAsync(null)).WebSocket,
			response.OutputStream,
			(status, contentType, length) =>
			{
				response.StatusCode = status;
				response.ContentType = contentType;
				if (length.HasValue) response.ContentLength64 = length.Value;
				else response.SendChunked = true;
			},
			(key, value) => response.Headers[key] = value,
			cookie => response.Headers.Add("Set-Cookie", cookie), response.Close, () => { });
	}

	internal void Prepare(KernRes res, long? length)
	{
		Begin(res.Status, res.ContentType, length);
		foreach ((string key, string value) in res.Headers)
			SetHeader(key, value);
		foreach (string cookie in res.Cookies)
			AddCookie(cookie);
	}
}
