using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Bytecode;
using Kern.Vm.Execution;
using Kern.Vm.Types;
using Kern.Vm.Values;

namespace Kern.Runtime.Security;

/// <summary>
/// <c>kern.security</c>: хеши SHA-2/SHA-3/BLAKE2b/BLAKE3, HMAC, AES-GCM и ChaCha20-Poly1305,
/// подписи RSA и Ed25519, JWT HS256, TOTP, PBKDF2, Argon2id и bcrypt, сравнение за
/// постоянное время и криптостойкие случайные байты. Ключи и данные — UTF-8 строки;
/// бинарные значения упаковываются в Base64 (хеши — в hex).
/// </summary>
[KernModule("kern.security")]
public static partial class SecurityApi
{
	private const int MaxRandomBytes = 1 << 20;
	private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

	/// <summary><c>sha3_256(text)</c>: hex SHA3-256.</summary>
	[KernMember]
	[KernName("sha3_256")]
	public static string Sha3_256(string text) => Hex(Sha3Hash.Sha3_256(Utf8.GetBytes(text)));

	/// <summary><c>sha3_512(text)</c>: hex SHA3-512.</summary>
	[KernMember]
	[KernName("sha3_512")]
	public static string Sha3_512(string text) => Hex(Sha3Hash.Sha3_512(Utf8.GetBytes(text)));

	/// <summary><c>blake2b(text)</c>: hex BLAKE2b-512.</summary>
	[KernMember]
	public static string Blake2b(string text) => Blake2b(text, 64);

	/// <summary><c>blake2b(text, size)</c>: hex BLAKE2b с дайджестом 1..64 байта.</summary>
	[KernMember]
	public static string Blake2b(string text, int size) =>
		Hex(Blake2bDigest(text, size, key: (string?)null));

	/// <summary><c>blake2b_keyed(key, text)</c>: hex BLAKE2b-512 с ключом до 64 байт UTF-8.</summary>
	[KernMember]
	public static string Blake2bKeyed(string key, string text) => Blake2bKeyed(key, text, 64);

	/// <summary><c>blake2b_keyed(key, text, size)</c>: keyed BLAKE2b с явным размером дайджеста.</summary>
	[KernMember]
	public static string Blake2bKeyed(string key, string text, int size) =>
		Hex(Blake2bDigest(text, size, key));

	/// <summary><c>blake3(text)</c>: hex BLAKE3-256 (32 байта).</summary>
	[KernMember]
	public static string Blake3(string text) => Blake3(text, 32);

	/// <summary><c>blake3(text, size)</c>: hex BLAKE3 с выходом 1..1024 байт (XOF).</summary>
	[KernMember]
	public static string Blake3(string text, int size) => Blake3Digest(text, size, key: null);

	/// <summary><c>blake3_keyed(key, text)</c>: keyed BLAKE3-256, ключ — ровно 32 байта UTF-8.</summary>
	[KernMember]
	public static string Blake3Keyed(string key, string text) => Blake3Keyed(key, text, 32);

	/// <summary><c>blake3_keyed(key, text, size)</c>: keyed BLAKE3 с явным размером выхода.</summary>
	[KernMember]
	public static string Blake3Keyed(string key, string text, int size)
	{
		byte[] keyBytes = Utf8.GetBytes(key);
		try
		{
			if (keyBytes.Length != 32)
				throw new KernPanic("security.blake3_keyed: ключ должен быть ровно 32 байта UTF-8");
			return Blake3Digest(text, size, keyBytes);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	private static string Blake3Digest(string text, int size, byte[]? key)
	{
		if (size is < 1 or > 1024)
			throw new KernPanic("security.blake3: размер выхода должен быть 1..1024 байта");
		return Convert.ToHexStringLower(Blake3Hash.Hash(Utf8.GetBytes(text), size, key));
	}

	/// <summary><c>ed25519_generate()</c>: Base64 32-байтового seed (private key).</summary>
	[KernMember]
	public static string Ed25519Generate()
	{
		byte[] seed = Ed25519.GenerateSeed();
		try
		{
			return Convert.ToBase64String(seed);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(seed);
		}
	}

	/// <summary><c>ed25519_public(private)</c>: Base64 32-байтового публичного ключа.</summary>
	[KernMember]
	public static string Ed25519Public(string privateKey)
	{
		byte[] seed = Seed(privateKey, "security.ed25519_public");
		try
		{
			return Convert.ToBase64String(Ed25519.PublicKey(seed));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(seed);
		}
	}

	/// <summary><c>ed25519_sign(private, text)</c>: Base64 64-байтовой подписи.</summary>
	[KernMember]
	public static KResult<string, string> Ed25519Sign(string privateKey, string text)
	{
		if (!TrySeed(privateKey, out byte[] seed))
			return KResult<string, string>.Failure("security.ed25519_sign: неверный private-ключ");
		try
		{
			return KResult<string, string>.Success(
				Convert.ToBase64String(Ed25519.Sign(seed, Utf8.GetBytes(text))));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(seed);
		}
	}

	/// <summary><c>ed25519_verify(public, text, signature)</c>: проверить Base64-подпись.</summary>
	[KernMember]
	public static bool Ed25519Verify(string publicKey, string text, string signature)
	{
		var keyBytes = new byte[32];
		var signatureBytes = new byte[64];
		if (!Convert.TryFromBase64String(publicKey, keyBytes, out int keyLength) || keyLength != keyBytes.Length ||
			!Convert.TryFromBase64String(signature, signatureBytes, out int signatureLength) || signatureLength != signatureBytes.Length)
			return false;

		return Ed25519.Verify(keyBytes, Utf8.GetBytes(text), signatureBytes);
	}

	private static byte[] Seed(string privateKey, string name) =>
		TrySeed(privateKey, out byte[] seed)
			? seed
			: throw new KernPanic($"{name}: private-ключ должен быть Base64 ровно 32 байт");

	private static bool TrySeed(string privateKey, out byte[] seed)
	{
		seed = new byte[32];
		if (!Convert.TryFromBase64String(privateKey, seed, out int length) || length != seed.Length)
		{
			CryptographicOperations.ZeroMemory(seed);
			return false;
		}
		return true;
	}

	private static byte[] Blake2bDigest(string text, int size, string? key)
	{
		byte[] keyBytes = key is null ? [] : Utf8.GetBytes(key);
		try
		{
			return Blake2bDigest(text, size, keyBytes);
		}
		finally
		{
			// Ключ — секрет: затираем даже пустой массив (операция дешёвая).
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	private static byte[] Blake2bDigest(string text, int size, ReadOnlySpan<byte> key)
	{
		if (size is < 1 or > 64)
			throw new KernPanic("security.blake2b: размер дайджеста должен быть 1..64 байта");
		if (key.Length > 64)
			throw new KernPanic("security.blake2b_keyed: ключ должен быть не длиннее 64 байт");
		return Blake2bHash.Hash(Utf8.GetBytes(text), size, key);
	}

	/// <summary><c>hmac_sha512(key, text)</c>: hex HMAC-SHA-512.</summary>
	[KernMember]
	public static string HmacSha512(string key, string text)
	{
		byte[] keyBytes = Utf8.GetBytes(key);
		try
		{
			return Hex(HMACSHA512.HashData(keyBytes, Utf8.GetBytes(text)));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	/// <summary><c>random_bytes(n)</c>: <c>list&lt;u8&gt;</c> из криптостойкого генератора.</summary>
	[KernMember]
	[KernReturn("list<u8>")]
	public static KValue RandomBytes(Interpreter interpreter, int count)
	{
		if (count < 0 || count > MaxRandomBytes)
			throw new KernPanic($"security.random_bytes: число байтов должно быть 0..{MaxRandomBytes}");
		byte[] bytes = RandomNumberGenerator.GetBytes(count);
		return KValue.Obj(new KList(interpreter.Types.Prim(PrimKind.U8), bytes.Select(KValue.U8)));
	}

	/// <summary><c>hex_encode(text)</c>: UTF-8 текст в hex.</summary>
	[KernMember]
	public static string HexEncode(string text) => Hex(Utf8.GetBytes(text));

	/// <summary><c>hex_decode(hex)</c>: hex в UTF-8 текст или <c>Err</c>.</summary>
	[KernMember]
	public static KResult<string, string> HexDecode(string text)
	{
		try
		{
			return KResult<string, string>.Success(Utf8.GetString(Convert.FromHexString(text)));
		}
		catch (FormatException)
		{
			return KResult<string, string>.Failure("security.hex_decode: неверный hex");
		}
	}

	/// <summary>
	/// <c>aes_gcm_encrypt(key, text)</c>: AES-GCM с 12-байтовым nonce и 16-байтовым тегом;
	/// результат — Base64(nonce || tag || ciphertext). Ключ — 16/24/32 байта UTF-8.
	/// </summary>
	[KernMember]
	public static KResult<string, string> AesGcmEncrypt(string key, string text)
	{
		byte[] keyBytes = KeyBytes("security.aes_gcm_encrypt", key);
		try
		{
			return AesGcmEncryptCore(keyBytes, text);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	/// <summary>Общая часть шифрования: длина ключа уже проверена, затиранием ключа владеет вызывающий.</summary>
	private static KResult<string, string> AesGcmEncryptCore(byte[] keyBytes, string text)
	{
		byte[] plain = Utf8.GetBytes(text);
		try
		{
			byte[] nonce = RandomNumberGenerator.GetBytes(12);
			byte[] cipher = new byte[plain.Length];
			byte[] tag = new byte[16];
			using var aes = new AesGcm(keyBytes, tag.Length);
			aes.Encrypt(nonce, plain, cipher, tag);
			return KResult<string, string>.Success(Convert.ToBase64String([.. nonce, .. tag, .. cipher]));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plain);
		}
	}

	/// <summary><c>aes_gcm_decrypt(key, blob)</c>: расшифровать результат <c>aes_gcm_encrypt</c>.</summary>
	[KernMember]
	public static KResult<string, string> AesGcmDecrypt(string key, string blob)
	{
		byte[] keyBytes = KeyBytes("security.aes_gcm_decrypt", key);
		try
		{
			return AesGcmDecryptCore(keyBytes, blob);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	private static KResult<string, string> AesGcmDecryptCore(byte[] keyBytes, string blob)
	{
		try
		{
			byte[] data = Convert.FromBase64String(blob);
			if (data.Length < 28)
				return KResult<string, string>.Failure("security.aes_gcm_decrypt: данные короче nonce+tag");
			byte[] plain = new byte[data.Length - 28];
			try
			{
				using var aes = new AesGcm(keyBytes, 16);
				aes.Decrypt(data[..12], data[28..], data[12..28], plain);
				return KResult<string, string>.Success(Utf8.GetString(plain));
			}
			finally
			{
				CryptographicOperations.ZeroMemory(plain);
			}
		}
		catch (CryptographicException)
		{
			return KResult<string, string>.Failure("security.aes_gcm_decrypt: неверный ключ или повреждённые данные");
		}
		catch (FormatException)
		{
			return KResult<string, string>.Failure("security.aes_gcm_decrypt: неверный Base64");
		}
	}

	/// <summary><c>chacha20_encrypt(key, text)</c>: ChaCha20-Poly1305, ключ 32 байта UTF-8.</summary>
	[KernMember]
	public static KResult<string, string> Chacha20Encrypt(string key, string text)
	{
		byte[] keyBytes = KeyBytes("security.chacha20_encrypt", key, required: 32);
		try
		{
			return Chacha20EncryptCore(keyBytes, text);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	private static KResult<string, string> Chacha20EncryptCore(byte[] keyBytes, string text)
	{
		byte[] plain = Utf8.GetBytes(text);
		try
		{
			byte[] nonce = RandomNumberGenerator.GetBytes(12);
			byte[] cipher = new byte[plain.Length];
			byte[] tag = new byte[16];
			using var chacha = new ChaCha20Poly1305(keyBytes);
			chacha.Encrypt(nonce, plain, cipher, tag);
			return KResult<string, string>.Success(Convert.ToBase64String([.. nonce, .. tag, .. cipher]));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plain);
		}
	}

	/// <summary><c>chacha20_decrypt(key, blob)</c>: расшифровать результат <c>chacha20_encrypt</c>.</summary>
	[KernMember]
	public static KResult<string, string> Chacha20Decrypt(string key, string blob)
	{
		byte[] keyBytes = KeyBytes("security.chacha20_decrypt", key, required: 32);
		try
		{
			return Chacha20DecryptCore(keyBytes, blob);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	private static KResult<string, string> Chacha20DecryptCore(byte[] keyBytes, string blob)
	{
		try
		{
			byte[] data = Convert.FromBase64String(blob);
			if (data.Length < 28)
				return KResult<string, string>.Failure("security.chacha20_decrypt: данные короче nonce+tag");
			byte[] plain = new byte[data.Length - 28];
			try
			{
				using var chacha = new ChaCha20Poly1305(keyBytes);
				chacha.Decrypt(data[..12], data[28..], data[12..28], plain);
				return KResult<string, string>.Success(Utf8.GetString(plain));
			}
			finally
			{
				CryptographicOperations.ZeroMemory(plain);
			}
		}
		catch (CryptographicException)
		{
			return KResult<string, string>.Failure("security.chacha20_decrypt: неверный ключ или повреждённые данные");
		}
		catch (FormatException)
		{
			return KResult<string, string>.Failure("security.chacha20_decrypt: неверный Base64");
		}
	}

	/// <summary><c>rsa_generate(bits)</c>: PKCS#8 private PEM (2048..4096 бит, кратно 8).</summary>
	[KernMember]
	public static string RsaGenerate(int bits)
	{
		if (bits is < 2048 or > 4096 || bits % 8 != 0)
			throw new KernPanic("security.rsa_generate: размер ключа должен быть 2048..4096 бит и кратен 8");
		using RSA rsa = RSA.Create(bits);
		return rsa.ExportPkcs8PrivateKeyPem();
	}

	/// <summary><c>rsa_public(private_pem)</c>: SubjectPublicKeyInfo PEM из private PEM.</summary>
	[KernMember]
	public static string RsaPublic(string privatePem)
	{
		try
		{
			using RSA rsa = RSA.Create();
			rsa.ImportFromPem(privatePem);
			return rsa.ExportSubjectPublicKeyInfoPem();
		}
		catch (Exception exception) when (exception is ArgumentException or CryptographicException)
		{
			throw new KernPanic($"security.rsa_public: неверный private-ключ PEM: {exception.Message}", exception);
		}
	}

	/// <summary><c>rsa_sign(private_pem, text)</c>: Base64-подпись SHA-256/PKCS#1.</summary>
	[KernMember]
	public static KResult<string, string> RsaSign(string privatePem, string text)
	{
		try
		{
			using RSA rsa = RSA.Create();
			rsa.ImportFromPem(privatePem);
			return KResult<string, string>.Success(Convert.ToBase64String(
				rsa.SignData(Utf8.GetBytes(text), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)));
		}
		catch (Exception exception) when (exception is ArgumentException or CryptographicException)
		{
			return KResult<string, string>.Failure($"security.rsa_sign: неверный private-ключ PEM: {exception.Message}");
		}
	}

	/// <summary><c>rsa_verify(public_pem, text, signature)</c>: проверить Base64-подпись.</summary>
	[KernMember]
	public static bool RsaVerify(string publicPem, string text, string signature)
	{
		try
		{
			using RSA rsa = RSA.Create();
			rsa.ImportFromPem(publicPem);
			return rsa.VerifyData(
				Utf8.GetBytes(text), Convert.FromBase64String(signature),
				HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
		}
		catch (Exception exception) when (exception is ArgumentException or CryptographicException or FormatException)
		{
			return false;
		}
	}

	/// <summary><c>jwt_sign(payload_json, secret)</c>: JWT HS256 (header/base64url/payload/подпись).</summary>
	[KernMember]
	public static string JwtSign(string payloadJson, string secret)
	{
		byte[] secretBytes = Utf8.GetBytes(secret);
		try
		{
			return JwtSignCore(payloadJson, secretBytes);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secretBytes);
		}
	}

	/// <summary>Общая часть <c>jwt_sign</c>: затиранием ключа владеет вызывающий.</summary>
	private static string JwtSignCore(string payloadJson, ReadOnlySpan<byte> secretBytes)
	{
		string header = Base64Url(Utf8.GetBytes("""{"alg":"HS256","typ":"JWT"}"""));
		string payload = Base64Url(Utf8.GetBytes(payloadJson));
		string signingInput = header + "." + payload;
		string signature = Base64Url(HMACSHA256.HashData(secretBytes, Utf8.GetBytes(signingInput)));
		return signingInput + "." + signature;
	}

	/// <summary><c>jwt_verify(token, secret)</c>: payload JSON или <c>Err</c>.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerify(string token, string secret)
	{
		byte[] secretBytes = Utf8.GetBytes(secret);
		try
		{
			return VerifyJwtSignature(token, secretBytes, "security.jwt_verify");
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secretBytes);
		}
	}

	/// <summary><c>jwt_verify_claims(token, secret)</c>: подпись и <c>exp</c>/<c>nbf</c> без допуска.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(string token, string secret) =>
		JwtVerifyClaims(token, secret, 0);

	/// <summary><c>jwt_verify_claims(token, secret, leeway)</c>: подпись и <c>exp</c>/<c>nbf</c> с допуском в секундах.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(string token, string secret, long leewaySeconds) =>
		JwtVerifyClaims(token, secret, leewaySeconds, "", "");

	/// <summary>
	/// <c>jwt_verify_claims(token, secret, leeway, issuer, audience)</c>: подпись, <c>exp</c>/<c>nbf</c>
	/// и ожидаемые <c>iss</c>/<c>aud</c>. Пустая строка отключает соответствующую проверку.
	/// </summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(
		string token,
		string secret,
		long leewaySeconds,
		string expectedIssuer,
		string expectedAudience)
	{
		byte[] secretBytes = Utf8.GetBytes(secret);
		try
		{
			return VerifyJwtClaims(
				token, secretBytes, leewaySeconds, expectedIssuer, expectedAudience,
				"security.jwt_verify_claims");
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secretBytes);
		}
	}

	/// <summary>
	/// Проверяет три части, заголовок HS256 и подпись; возвращает payload JSON.
	/// <paramref name="name"/> задаёт префикс сообщений об ошибке.
	/// </summary>
	private static KResult<string, string> VerifyJwtSignature(
		string token,
		ReadOnlySpan<byte> secretBytes,
		string name)
	{
		string[] parts = token.Split('.');
		if (parts.Length != 3)
			return KResult<string, string>.Failure($"{name}: ожидался токен из трёх частей");
		if (!HasHs256Header(parts[0]))
			return KResult<string, string>.Failure($"{name}: заголовок должен содержать alg=HS256");

		try
		{
			byte[] expected = HMACSHA256.HashData(secretBytes, Utf8.GetBytes(parts[0] + "." + parts[1]));
			if (!CryptographicOperations.FixedTimeEquals(expected, FromBase64Url(parts[2])))
				return KResult<string, string>.Failure($"{name}: неверная подпись");
			return KResult<string, string>.Success(Utf8.GetString(FromBase64Url(parts[1])));
		}
		catch (FormatException)
		{
			return KResult<string, string>.Failure($"{name}: неверный Base64URL");
		}
	}

	/// <summary>
	/// Проверка подписи и стандартных claims: <c>exp</c>/<c>nbf</c> учитываются, если присутствуют;
	/// <c>iss</c>/<c>aud</c> проверяются при непустом ожидаемом значении.
	/// </summary>
	private static KResult<string, string> VerifyJwtClaims(
		string token,
		ReadOnlySpan<byte> secretBytes,
		long leewaySeconds,
		string expectedIssuer,
		string expectedAudience,
		string name)
	{
		if (leewaySeconds < 0)
			return KResult<string, string>.Failure($"{name}: leeway должен быть >= 0");

		KResult<string, string> signature = VerifyJwtSignature(token, secretBytes, name);
		if (!signature.IsOk)
			return signature;

		string payload = signature.Ok;
		try
		{
			using JsonDocument document = JsonDocument.Parse(payload);
			JsonElement root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
				return KResult<string, string>.Failure($"{name}: payload должен быть JSON-объектом");

			long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			if (root.TryGetProperty("exp", out JsonElement expiration))
			{
				if (!TryNumericDate(expiration, out long expiresAt))
					return KResult<string, string>.Failure($"{name}: exp должен быть числом");
				if (now - leewaySeconds >= expiresAt)
					return KResult<string, string>.Failure($"{name}: срок действия токена истёк");
			}

			if (root.TryGetProperty("nbf", out JsonElement notBefore))
			{
				if (!TryNumericDate(notBefore, out long validFrom))
					return KResult<string, string>.Failure($"{name}: nbf должен быть числом");
				if (validFrom > now + leewaySeconds)
					return KResult<string, string>.Failure($"{name}: токен ещё не действует");
			}

			if (expectedIssuer.Length > 0)
			{
				if (!root.TryGetProperty("iss", out JsonElement issuer) ||
					issuer.ValueKind != JsonValueKind.String)
					return KResult<string, string>.Failure($"{name}: отсутствует iss");
				if (issuer.GetString() != expectedIssuer)
					return KResult<string, string>.Failure($"{name}: неверный iss");
			}

			if (expectedAudience.Length > 0 && !AudienceMatches(root, expectedAudience))
				return KResult<string, string>.Failure($"{name}: неверный aud");

			return KResult<string, string>.Success(payload);
		}
		catch (JsonException)
		{
			return KResult<string, string>.Failure($"{name}: payload не JSON");
		}
	}

	/// <summary>NumericDate JWT: целое число секунд; дробное значение усекается.</summary>
	private static bool TryNumericDate(JsonElement element, out long value)
	{
		value = 0;
		if (element.ValueKind != JsonValueKind.Number)
			return false;
		if (element.TryGetInt64(out value))
			return true;
		if (!element.TryGetDouble(out double number) ||
			double.IsNaN(number) || double.IsInfinity(number) ||
			number < long.MinValue || number > long.MaxValue)
			return false;
		value = (long)number;
		return true;
	}

	/// <summary><c>aud</c> может быть строкой или массивом строк.</summary>
	private static bool AudienceMatches(JsonElement root, string expected)
	{
		if (!root.TryGetProperty("aud", out JsonElement audience))
			return false;
		return audience.ValueKind switch
		{
			JsonValueKind.String => audience.GetString() == expected,
			JsonValueKind.Array => audience.EnumerateArray().Any(item =>
				item.ValueKind == JsonValueKind.String && item.GetString() == expected),
			_ => false,
		};
	}

	/// <summary>Проверяет, что JWT-заголовок — корректный JSON с <c>"alg":"HS256"</c>.</summary>
	private static bool HasHs256Header(string encodedHeader)
	{
		try
		{
			using JsonDocument document = JsonDocument.Parse(FromBase64Url(encodedHeader));
			return document.RootElement.ValueKind == JsonValueKind.Object &&
				document.RootElement.TryGetProperty("alg", out JsonElement algorithm) &&
				algorithm.ValueKind == JsonValueKind.String &&
				algorithm.GetString() == "HS256";
		}
		catch (Exception exception) when (exception is FormatException or JsonException)
		{
			return false;
		}
	}

	private static byte[] KeyBytes(string name, string key, int? required = null) =>
		ValidateKey(name, Utf8.GetBytes(key), required);

	/// <summary>Проверяет длину ключа и затирает буфер при ошибке; владение возвращённым массивом — у вызывающего.</summary>
	internal static byte[] ValidateKey(string name, byte[] bytes, int? required = null)
	{
		if (bytes.Length is not (16 or 24 or 32) || (required is { } size && bytes.Length != size))
		{
			CryptographicOperations.ZeroMemory(bytes);
			throw new KernPanic($"{name}: ключ должен быть {(required is { } exact ? $"{exact}" : "16, 24 или 32")} байт");
		}
		return bytes;
	}

	private static string Hex(byte[] bytes) => Convert.ToHexStringLower(bytes);

	private static string Base64Url(byte[] bytes) =>
		Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

	private static byte[] FromBase64Url(string text)
	{
		string padded = text.Replace('-', '+').Replace('_', '/');
		return Convert.FromBase64String(padded + new string('=', (4 - padded.Length % 4) % 4));
	}
}

/// <summary>Значение <c>secret&lt;str&gt;</c>: не печатается и не сериализуется открыто.</summary>
[KernType("secret", GenericArity = 1)]
public sealed class KernSecret
{
	public KernSecret(string value) => Value = value;

	public string Value { get; }
}

/// <summary>Фабрика и члены <c>secret&lt;str&gt;</c> (spec §16): <c>reveal()</c> и маскирующий <c>to_str()</c>.</summary>
[KernType("secret", GenericArity = 1)]
public static class SecretApi
{
	/// <summary><c>secret(text)</c>: обернуть секрет; в логах и <c>to_str</c> он виден как <c>secret(***)</c>.</summary>
	[KernCtor]
	[KernName("secret")]
	[KernReturn("secret<str>")]
	public static KValue Create(string value) => KValue.Obj(new KNativeBox(new KernSecret(value)));

	/// <summary><c>s.reveal()</c>: настоящее значение (осознанное раскрытие).</summary>
	[KernMember]
	public static string Reveal(KNativeBox self) => Require(self).Value;

	/// <summary><c>s.to_str()</c>: маска, не раскрывающая секрет.</summary>
	[KernMember]
	[KernName("to_str")]
	public static string ToStr(KNativeBox self) => "secret(***)";

	/// <summary><c>s.len</c>: длина секрета (без раскрытия содержимого).</summary>
	[KernProperty]
	public static int Len(KNativeBox self) => Require(self).Value.Length;

	private static KernSecret Require(KNativeBox self) => self.Value switch
	{
		KernSecret secret => secret,
		_ => throw new KernPanic($"ожидался secret<str>, получено {self.Value.GetType().Name}"),
	};
}
