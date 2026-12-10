using System.Security.Cryptography;
using Kern.Binding.Attributes;
using Kern.Binding.Values;
using Kern.Vm.Execution;
using Kern.Vm.Values;

namespace Kern.Runtime.Security;

/// <summary>
/// Перегрузки <c>kern.security</c> с байтовыми ключами и seed:
/// <c>list&lt;u8&gt;</c>/<c>array&lt;u8&gt;</c> вместо UTF-8 строки. Байты копируются
/// во временный буфер, который затирается после вызова; исходную коллекцию
/// вызывающий код может очистить сам.
/// </summary>
public static partial class SecurityApi
{
	/// <summary><c>hmac_sha512(key: collection&lt;u8&gt;, text)</c>: hex HMAC-SHA-512.</summary>
	[KernMember]
	public static string HmacSha512([KernParameterType("collection<u8>")] KValue key, string text)
	{
		byte[] keyBytes = ByteArguments.From(key, "security.hmac_sha512");
		try
		{
			return Hex(HMACSHA512.HashData(keyBytes, Utf8.GetBytes(text)));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	/// <summary><c>blake2b_keyed(key: collection&lt;u8&gt;, text)</c>: keyed BLAKE2b-512.</summary>
	[KernMember]
	public static string Blake2bKeyed([KernParameterType("collection<u8>")] KValue key, string text) =>
		Blake2bKeyed(key, text, 64);

	/// <summary><c>blake2b_keyed(key: collection&lt;u8&gt;, text, size)</c>: keyed BLAKE2b с размером дайджеста.</summary>
	[KernMember]
	public static string Blake2bKeyed([KernParameterType("collection<u8>")] KValue key, string text, int size)
	{
		byte[] keyBytes = ByteArguments.From(key, "security.blake2b_keyed");
		try
		{
			return Hex(Blake2bDigest(text, size, keyBytes));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	/// <summary><c>blake3_keyed(key: collection&lt;u8&gt;, text)</c>: keyed BLAKE3-256.</summary>
	[KernMember]
	public static string Blake3Keyed([KernParameterType("collection<u8>")] KValue key, string text) =>
		Blake3Keyed(key, text, 32);

	/// <summary><c>blake3_keyed(key: collection&lt;u8&gt;, text, size)</c>: keyed BLAKE3 с размером выхода.</summary>
	[KernMember]
	public static string Blake3Keyed([KernParameterType("collection<u8>")] KValue key, string text, int size)
	{
		byte[] keyBytes = ByteArguments.From(key, "security.blake3_keyed");
		try
		{
			if (keyBytes.Length != 32)
				throw new KernPanic("security.blake3_keyed: ключ должен быть ровно 32 байта");
			return Blake3Digest(text, size, keyBytes);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(keyBytes);
		}
	}

	/// <summary><c>aes_gcm_encrypt(key: collection&lt;u8&gt;, text)</c>: ключ 16/24/32 байта.</summary>
	[KernMember]
	public static KResult<string, string> AesGcmEncrypt(
		[KernParameterType("collection<u8>")] KValue key,
		string text)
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

	/// <summary><c>aes_gcm_decrypt(key: collection&lt;u8&gt;, blob)</c>: расшифровать результат шифрования.</summary>
	[KernMember]
	public static KResult<string, string> AesGcmDecrypt(
		[KernParameterType("collection<u8>")] KValue key,
		string blob)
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

	/// <summary><c>chacha20_encrypt(key: collection&lt;u8&gt;, text)</c>: ключ ровно 32 байта.</summary>
	[KernMember]
	public static KResult<string, string> Chacha20Encrypt(
		[KernParameterType("collection<u8>")] KValue key,
		string text)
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

	/// <summary><c>chacha20_decrypt(key: collection&lt;u8&gt;, blob)</c>: расшифровать результат шифрования.</summary>
	[KernMember]
	public static KResult<string, string> Chacha20Decrypt(
		[KernParameterType("collection<u8>")] KValue key,
		string blob)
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

	/// <summary><c>ed25519_public(seed: collection&lt;u8&gt;)</c>: открытый ключ в Base64.</summary>
	[KernMember]
	public static string Ed25519Public([KernParameterType("collection<u8>")] KValue privateKey)
	{
		byte[] seed = ByteArguments.From(privateKey, "security.ed25519_public");
		try
		{
			if (seed.Length != 32)
				throw new KernPanic("security.ed25519_public: private-ключ должен быть ровно 32 байта");
			return Convert.ToBase64String(Ed25519.PublicKey(seed));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(seed);
		}
	}

	/// <summary><c>ed25519_sign(seed: collection&lt;u8&gt;, text)</c>: подпись в Base64.</summary>
	[KernMember]
	public static KResult<string, string> Ed25519Sign(
		[KernParameterType("collection<u8>")] KValue privateKey,
		string text)
	{
		byte[] seed = ByteArguments.From(privateKey, "security.ed25519_sign");
		try
		{
			if (seed.Length != 32)
				return KResult<string, string>.Failure(
					"security.ed25519_sign: private-ключ должен быть ровно 32 байта");
			return KResult<string, string>.Success(
				Convert.ToBase64String(Ed25519.Sign(seed, Utf8.GetBytes(text))));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(seed);
		}
	}

	/// <summary><c>jwt_sign(payload_json, secret: collection&lt;u8&gt;)</c>: ключ HS256 в байтах.</summary>
	[KernMember]
	public static string JwtSign(string payloadJson, [KernParameterType("collection<u8>")] KValue secret)
	{
		byte[] secretBytes = ByteArguments.From(secret, "security.jwt_sign");
		try
		{
			return JwtSignCore(payloadJson, secretBytes);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secretBytes);
		}
	}

	/// <summary><c>jwt_verify(token, secret: collection&lt;u8&gt;)</c>: ключ HS256 в байтах.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerify(
		string token,
		[KernParameterType("collection<u8>")] KValue secret)
	{
		byte[] secretBytes = ByteArguments.From(secret, "security.jwt_verify");
		try
		{
			return VerifyJwtSignature(token, secretBytes, "security.jwt_verify");
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secretBytes);
		}
	}

	/// <summary><c>jwt_verify_claims(token, secret: collection&lt;u8&gt;)</c>: подпись и <c>exp</c>/<c>nbf</c>.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(
		string token,
		[KernParameterType("collection<u8>")] KValue secret) =>
		JwtVerifyClaims(token, secret, 0);

	/// <summary><c>jwt_verify_claims(token, secret: collection&lt;u8&gt;, leeway)</c>.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(
		string token,
		[KernParameterType("collection<u8>")] KValue secret,
		long leewaySeconds) =>
		JwtVerifyClaims(token, secret, leewaySeconds, "", "");

	/// <summary><c>jwt_verify_claims(token, secret: collection&lt;u8&gt;, leeway, issuer, audience)</c>.</summary>
	[KernMember]
	public static KResult<string, string> JwtVerifyClaims(
		string token,
		[KernParameterType("collection<u8>")] KValue secret,
		long leewaySeconds,
		string expectedIssuer,
		string expectedAudience)
	{
		byte[] secretBytes = ByteArguments.From(secret, "security.jwt_verify_claims");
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

	private static byte[] KeyBytes(string name, KValue key, int? required = null) =>
		ValidateKey(name, ByteArguments.From(key, name), required);
}
