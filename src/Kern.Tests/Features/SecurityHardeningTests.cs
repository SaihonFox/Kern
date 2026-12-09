using System.Security.Cryptography;
using System.Text;
using Kern.Runtime.Crypto;
using Kern.Runtime.Security;
using Kern.Vm.Execution;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Негативные сценарии <c>kern.security</c>/<c>kern.crypto</c>: повреждённый PEM, параметры RSA,
/// алгоритм JWT, подделанные шифротексты и теги, неверные длины ключей/подписей и пустой PBKDF2-хеш.
/// </summary>
[Collection("timing")]
public sealed class SecurityHardeningTests
{
	private const string AesKey = "0123456789abcdef";
	private const string ChachaKey = "0123456789abcdef0123456789abcdef";

	[Fact]
	public void Rsa_malformed_pem_never_escapes_as_a_raw_dotnet_exception()
	{
		const string garbage = "not a PEM";
		const string brokenPem = "-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----";

		Assert.Throws<KernPanic>(() => SecurityApi.RsaPublic(garbage));
		Assert.Throws<KernPanic>(() => SecurityApi.RsaPublic(brokenPem));
		Assert.False(SecurityApi.RsaSign(garbage, "text").IsOk);
		Assert.False(SecurityApi.RsaSign(brokenPem, "text").IsOk);
		Assert.False(SecurityApi.RsaVerify(garbage, "text", "AAAA"));
		Assert.False(SecurityApi.RsaVerify(brokenPem, "text", "AAAA"));
	}

	[Fact]
	public void Rsa_verify_rejects_bad_signature_encodings_with_the_real_key()
	{
		string privatePem = SecurityApi.RsaGenerate(2048);
		string publicPem = SecurityApi.RsaPublic(privatePem);
		string signature = SecurityApi.RsaSign(privatePem, "payload").Ok;

		Assert.False(SecurityApi.RsaVerify(publicPem, "payload", "%%%"));
		Assert.False(SecurityApi.RsaVerify(publicPem, "payload", Convert.ToBase64String(new byte[16])));
		Assert.False(SecurityApi.RsaVerify(publicPem, "payload", signature[..^4]));
		Assert.True(SecurityApi.RsaVerify(publicPem, "payload", signature));
	}

	[Theory]
	[InlineData(1024)]
	[InlineData(2047)]
	[InlineData(2049)]
	[InlineData(2052)]
	[InlineData(4097)]
	public void Rsa_generate_requires_2048_to_4096_and_a_multiple_of_8(int bits) =>
		Assert.Throws<KernPanic>(() => SecurityApi.RsaGenerate(bits));

	[Fact]
	public void Jwt_verify_requires_the_hs256_header()
	{
		const string secret = "secret";
		const string payload = """{"sub":"1"}""";
		string payloadPart = Base64Url(payload);

		Assert.False(SecurityApi.JwtVerify(SignedToken("""{"alg":"none","typ":"JWT"}""", payloadPart, secret), secret).IsOk);
		Assert.False(SecurityApi.JwtVerify(SignedToken("""{"alg":"HS512","typ":"JWT"}""", payloadPart, secret), secret).IsOk);
		Assert.False(SecurityApi.JwtVerify(SignedToken("""{"alg":"hs256","typ":"JWT"}""", payloadPart, secret), secret).IsOk);

		string malformed = Base64Url("not json") + "." + payloadPart + ".";
		Assert.False(SecurityApi.JwtVerify(malformed, secret).IsOk);
		Assert.False(SecurityApi.JwtVerify("***." + payloadPart + ".", secret).IsOk);
		Assert.False(SecurityApi.JwtVerify("." + payloadPart + ".", secret).IsOk);

		// Заголовок с alg=HS256 и корректной подписью по-прежнему принимается.
		Assert.True(SecurityApi.JwtVerify(SignedToken("""{"alg":"HS256","typ":"JWT"}""", payloadPart, secret), secret).IsOk);
	}

	[Fact]
	public void Aes_gcm_rejects_tampered_ciphertext_tag_and_bad_encodings()
	{
		string blob = SecurityApi.AesGcmEncrypt(AesKey, "payload").Ok;
		byte[] bytes = Convert.FromBase64String(blob);

		byte[] tamperedCipher = (byte[])bytes.Clone();
		tamperedCipher[^1] ^= 1;
		Assert.False(SecurityApi.AesGcmDecrypt(AesKey, Convert.ToBase64String(tamperedCipher)).IsOk);

		byte[] tamperedTag = (byte[])bytes.Clone();
		tamperedTag[12] ^= 1;
		Assert.False(SecurityApi.AesGcmDecrypt(AesKey, Convert.ToBase64String(tamperedTag)).IsOk);

		Assert.False(SecurityApi.AesGcmDecrypt(AesKey, "%%%").IsOk);
		Assert.False(SecurityApi.AesGcmDecrypt(AesKey, Convert.ToBase64String(new byte[27])).IsOk);
		Assert.Throws<KernPanic>(() => SecurityApi.AesGcmEncrypt("short", "payload"));
		Assert.Throws<KernPanic>(() => SecurityApi.AesGcmDecrypt("short", blob));
	}

	[Fact]
	public void Chacha20_rejects_tampered_ciphertext_tag_and_bad_encodings()
	{
		string blob = SecurityApi.Chacha20Encrypt(ChachaKey, "payload").Ok;
		byte[] bytes = Convert.FromBase64String(blob);

		byte[] tamperedCipher = (byte[])bytes.Clone();
		tamperedCipher[^1] ^= 1;
		Assert.False(SecurityApi.Chacha20Decrypt(ChachaKey, Convert.ToBase64String(tamperedCipher)).IsOk);

		byte[] tamperedTag = (byte[])bytes.Clone();
		tamperedTag[12] ^= 1;
		Assert.False(SecurityApi.Chacha20Decrypt(ChachaKey, Convert.ToBase64String(tamperedTag)).IsOk);

		Assert.False(SecurityApi.Chacha20Decrypt(ChachaKey, "%%%").IsOk);
		Assert.False(SecurityApi.Chacha20Decrypt(ChachaKey, Convert.ToBase64String(new byte[20])).IsOk);
		Assert.Throws<KernPanic>(() => SecurityApi.Chacha20Encrypt("short", "payload"));
	}

	[Fact]
	public void Ed25519_verify_returns_false_for_bad_lengths_and_tampered_signatures()
	{
		string privateKey = SecurityApi.Ed25519Generate();
		string publicKey = SecurityApi.Ed25519Public(privateKey);
		byte[] signature = Convert.FromBase64String(SecurityApi.Ed25519Sign(privateKey, "payload").Ok);

		Assert.False(SecurityApi.Ed25519Verify(publicKey, "payload", Convert.ToBase64String(new byte[63])));
		Assert.False(SecurityApi.Ed25519Verify(publicKey, "payload", Convert.ToBase64String(new byte[65])));
		Assert.False(SecurityApi.Ed25519Verify(Convert.ToBase64String(new byte[31]), "payload", Convert.ToBase64String(signature)));
		Assert.False(SecurityApi.Ed25519Verify(publicKey, "payload", "***"));

		byte[] tampered = (byte[])signature.Clone();
		tampered[0] ^= 1;
		Assert.False(SecurityApi.Ed25519Verify(publicKey, "payload", Convert.ToBase64String(tampered)));
	}

	[Fact]
	public void Hex_decode_returns_err_for_invalid_hex()
	{
		Assert.False(SecurityApi.HexDecode("zz").IsOk);
		Assert.False(SecurityApi.HexDecode("abc").IsOk);
		Assert.False(SecurityApi.HexDecode("0g").IsOk);
		Assert.True(SecurityApi.HexDecode("").IsOk);
		Assert.Equal("abc", SecurityApi.HexDecode(SecurityApi.HexEncode("abc")).Ok);
	}

	[Fact]
	public void Crypto_module_matches_vectors_and_rejects_bad_encodings()
	{
		Assert.Equal("900150983cd24fb0d6963f7d28e17f72", CryptoApi.Md5("abc"));
		Assert.Equal("a9993e364706816aba3e25717850c26c9cd0d89d", CryptoApi.Sha1("abc"));
		// RFC 4231, тест 2: HMAC-SHA-256.
		Assert.Equal(
			"5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843",
			CryptoApi.HmacSha256("Jefe", "what do ya want for nothing?"));

		string encoded = CryptoApi.Base64Encode("текст");
		Assert.Equal("текст", CryptoApi.Base64Decode(encoded).Ok);
		Assert.False(CryptoApi.Base64Decode("%%%").IsOk);
		Assert.Equal(32, CryptoApi.RandomHex(16).Length);
		Assert.Throws<KernPanic>(() => CryptoApi.RandomHex(-1));
		Assert.Throws<KernPanic>(() => CryptoApi.RandomHex(4097));
	}

	[Fact]
	public void Pbkdf2_round_trips_and_rejects_a_forged_or_empty_record()
	{
		string encoded = CryptoApi.HashPassword("пароль🔐");
		Assert.True(CryptoApi.VerifyPassword("пароль🔐", encoded));
		Assert.False(CryptoApi.VerifyPassword("wrong", encoded));

		// Пустой хеш раньше совпадал с пустым результатом вывода: любой пароль принимался.
		Assert.False(CryptoApi.VerifyPassword("anything", "pbkdf2$100000$c2FsdHNhbHQ=$"));
		Assert.False(CryptoApi.VerifyPassword("anything", "pbkdf2$100000$$"));
		Assert.False(CryptoApi.VerifyPassword("anything", "pbkdf2$0$c2FsdHNhbHQ=$" + Convert.ToBase64String(new byte[32])));
		Assert.False(CryptoApi.VerifyPassword("anything", "pbkdf2$2000000$c2FsdHNhbHQ=$" + Convert.ToBase64String(new byte[32])));
		Assert.False(CryptoApi.VerifyPassword("anything", "pbkdf2$100000$%%%$" + Convert.ToBase64String(new byte[32])));
	}

	private static string SignedToken(string headerJson, string payloadPart, string secret)
	{
		string header = Base64Url(headerJson);
		string signingInput = header + "." + payloadPart;
		byte[] signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signingInput));
		return signingInput + "." + Base64UrlBytes(signature);
	}

	private static string Base64Url(string text) => Base64UrlBytes(Encoding.UTF8.GetBytes(text));

	private static string Base64UrlBytes(byte[] bytes) =>
		Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
