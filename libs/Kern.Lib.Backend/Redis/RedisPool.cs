using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Kern.Lib.Backend.Redis;

internal sealed class RedisFailure() : IOException("Хранилище Redis недоступно");

/// <summary>Одна команда на арендованный канал. Не повторяем запись при потере ответа.</summary>
internal static class RedisPool
{
	private static readonly List<Connection> Idle = [];
	private static readonly SemaphoreSlim Slots = new(32, 32);
	private static readonly Timer Cleanup = new(_ => Trim(), null, 30000, 30000);

	internal static long Integer(RedisEndpoint endpoint, params string[] args) =>
		Execute(endpoint, args, c => c.Number(':')).GetAwaiter().GetResult();

	internal static string[] Array(RedisEndpoint endpoint, params string[] args) =>
		Execute(endpoint, args, c => c.Strings()).GetAwaiter().GetResult();

	private static void Trim()
	{
		lock (Idle)
		{
			for (int i = Idle.Count - 1; i >= 0; i--)
				if (Idle[i].Expired)
				{
					Idle[i].Dispose();
					Idle.RemoveAt(i);
				}
		}
	}

	private static Connection Rent(RedisEndpoint endpoint)
	{
		lock (Idle)
		{
			for (int i = Idle.Count - 1; i >= 0; i--)
			{
				Connection candidate = Idle[i];
				if (candidate.Endpoint != endpoint) continue;
				Idle.RemoveAt(i);
				if (!candidate.Expired && candidate.Usable) return candidate;
				candidate.Dispose();
			}
		}
		return new Connection(endpoint);
	}

	private static async Task<T> Execute<T>(RedisEndpoint endpoint, string[] args, Func<Connection, Task<T>> read)
	{
		using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
		try
		{
			await Slots.WaitAsync(deadline.Token).ConfigureAwait(false);
			Connection? connection = null;
			try
			{
				connection = Rent(endpoint);
				await connection.Open(deadline.Token).ConfigureAwait(false);
				await connection.Send(args).ConfigureAwait(false);
				T result = await read(connection).ConfigureAwait(false);
				lock (Idle)
				{
					if (Idle.Count < 32)
					{
						connection.Returned = Environment.TickCount64;
						Idle.Add(connection);
						connection = null;
					}
				}
				return result;
			}
			finally
			{
				connection?.Dispose();
				Slots.Release();
			}
		}
		catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or
			ArgumentException or AuthenticationException or CryptographicException or ObjectDisposedException)
		{
			// В ответах Redis могут быть секреты.
			throw new RedisFailure();
		}
	}

	private sealed class Connection(RedisEndpoint endpoint) : IDisposable
	{
		private readonly TcpClient _client = new() { NoDelay = true };
		private Stream? _stream;
		private CancellationToken _token;
		private readonly byte[] _buffer = new byte[4096];
		private int _pos, _end;
		internal RedisEndpoint Endpoint => endpoint;
		internal long Returned { get; set; }
		internal bool Expired => Environment.TickCount64 - Returned >= 30000;
		internal bool Usable => _pos == _end && !_client.Client.Poll(0, SelectMode.SelectRead);

		public void Dispose()
		{
			_client.Dispose();
			_stream?.Dispose();
		}

		internal async Task Open(CancellationToken token)
		{
			_token = token;
			if (_stream is not null) return;
			await _client.ConnectAsync(endpoint.Host, endpoint.Port, token).ConfigureAwait(false);
			_stream = _client.GetStream();
			if (endpoint.Tls)
			{
				var tls = new SslStream(_stream);
				_stream = tls;
				var options = new SslClientAuthenticationOptions { TargetHost = endpoint.Host };
				if (endpoint.TrustedRoot is { } root)
					options.CertificateChainPolicy = new X509ChainPolicy
					{
						TrustMode = X509ChainTrustMode.CustomRootTrust,
						CustomTrustStore = { root },
						RevocationMode = X509RevocationMode.NoCheck,
					};
				await tls.AuthenticateAsClientAsync(options, token).ConfigureAwait(false);
			}
			if (endpoint.Password is { } password)
				await ExpectOk(endpoint.Username.Length == 0 ? ["AUTH", password] :
					["AUTH", endpoint.Username, password]).ConfigureAwait(false);
			if (endpoint.Database != 0)
				await ExpectOk(["SELECT", endpoint.Database.ToString(CultureInfo.InvariantCulture)]).ConfigureAwait(false);
		}

		private async Task ExpectOk(string[] args)
		{
			await Send(args).ConfigureAwait(false);
			if (await Line().ConfigureAwait(false) != "+OK") throw new RedisFailure();
		}

		internal async Task Send(string[] args)
		{
			var request = new StringBuilder();
			request.Append('*').Append(args.Length).Append("\r\n");
			foreach (string arg in args)
				request.Append('$').Append(Encoding.UTF8.GetByteCount(arg)).Append("\r\n").Append(arg).Append("\r\n");
			await _stream!.WriteAsync(Encoding.UTF8.GetBytes(request.ToString()), _token).ConfigureAwait(false);
		}

		private async ValueTask<byte> ReadByte()
		{
			if (_pos == _end)
			{
				_pos = 0;
				_end = await _stream!.ReadAsync(_buffer, _token).ConfigureAwait(false);
				if (_end == 0) throw new RedisFailure();
			}
			return _buffer[_pos++];
		}

		private async Task<string> Line()
		{
			var line = new StringBuilder();
			while (line.Length < 128)
			{
				byte b = await ReadByte().ConfigureAwait(false);
				if (b != '\r') line.Append((char)b);
				else if (await ReadByte().ConfigureAwait(false) == '\n') return line.ToString();
				else throw new RedisFailure();
			}
			throw new RedisFailure();
		}

		internal async Task<long> Number(char marker)
		{
			string line = await Line().ConfigureAwait(false);
			if (line.Length < 2 || line[0] != marker ||
				!long.TryParse(line.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out long value))
				throw new RedisFailure();
			return value;
		}

		internal async Task<string[]> Strings()
		{
			long count = await Number('*').ConfigureAwait(false);
			if (count > 65536) throw new RedisFailure();
			var result = new string[count];
			long remaining = 64 * 1024 * 1024;
			for (int i = 0; i < count; i++)
			{
				long size = await Number('$').ConfigureAwait(false);
				if ((remaining -= size) < 0) throw new RedisFailure();
				byte[] bytes = new byte[size];
				int buffered = System.Math.Min(bytes.Length, _end - _pos);
				_buffer.AsSpan(_pos, buffered).CopyTo(bytes);
				_pos += buffered;
				if (buffered < bytes.Length)
					await _stream!.ReadExactlyAsync(bytes.AsMemory(buffered), _token).ConfigureAwait(false);
				if (await Line().ConfigureAwait(false) != "") throw new RedisFailure();
				result[i] = Encoding.UTF8.GetString(bytes);
			}
			return result;
		}
	}
}
