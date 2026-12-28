using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using Kern.Vm.Execution;

namespace Kern.Lib.Backend.Redis;

internal sealed record RedisEndpoint(
	string Host, int Port, string Username = "", string? Password = null, int Database = 0, bool Tls = false,
	X509Certificate2? TrustedRoot = null)
{
	public override string ToString() => $"{Host}:{Port}/{Database}";

	internal static RedisEndpoint Parse(string url, string prefix)
	{
		if (string.IsNullOrWhiteSpace(prefix)) throw new KernPanic("Redis: нужен непустой префикс");
		if (string.IsNullOrWhiteSpace(url) ||
			!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
			uri.Scheme is not ("redis" or "rediss"))
			throw new KernPanic(
				"Redis: ожидается URL вида redis://[user:password@]host[:port][/db] или rediss://...");
		string host = uri.DnsSafeHost;
		if (string.IsNullOrWhiteSpace(host) || uri.Query.Length > 0 || uri.Fragment.Length > 0)
			throw new KernPanic("Redis: URL должен содержать хост без query и fragment");
		int port = uri.Port < 0 ? 6379 : uri.Port;
		if (port is < 1 or > 65535)
			throw new KernPanic("Redis: порт Redis должен быть в диапазоне 1..65535");

		string username = "";
		string? password = null;
		if (uri.UserInfo.Length > 0)
		{
			string userInfo = uri.UserInfo;
			int colon = userInfo.IndexOf(':');
			if (colon < 0)
				throw new KernPanic(
					"Redis: логин и пароль Redis в URL задаются через двоеточие user:password");
			username = Uri.UnescapeDataString(userInfo[..colon]);
			password = Uri.UnescapeDataString(userInfo[(colon + 1)..]);
			if (password.Length == 0)
				throw new KernPanic("Redis: пароль Redis не может быть пустым");
		}

		int database = 0;
		string path = uri.AbsolutePath;
		if (path is not ("" or "/"))
		{
			if (!path.StartsWith('/') ||
				!int.TryParse(path[1..], NumberStyles.None, CultureInfo.InvariantCulture, out database) ||
				database < 0)
				throw new KernPanic("Redis: номер базы Redis в URL должен быть неотрицательным целым");
		}

		return new RedisEndpoint(host, port, username, password, database, uri.Scheme == "rediss");
	}
}
