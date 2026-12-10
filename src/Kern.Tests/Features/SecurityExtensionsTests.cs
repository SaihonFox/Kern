using System.Security.Cryptography;
using System.Text;
using Kern.Runtime.Crypto;
using Kern.Runtime.Security;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// Расширения <c>kern.security</c> 2026-12-10: <c>jwt_verify_claims</c> с <c>exp</c>/<c>nbf</c>/
/// <c>iss</c>/<c>aud</c> и байтовые перегрузки ключей/паролей (<c>list&lt;u8&gt;</c>).
/// </summary>
[Collection("timing")]
public sealed class SecurityExtensionsTests
{
	private static KValue Bytes(params byte[] bytes) =>
		KValue.Obj(new KList(null, bytes.Select(KValue.U8)));

	private static KValue Utf8Bytes(string text) => Bytes(Encoding.UTF8.GetBytes(text));

	[Fact]
	public void Jwt_claims_check_expiration_not_before_issuer_and_audience()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		string valid =
			$"{{\"exp\":{now + 60},\"nbf\":{now - 60},\"iss\":\"issuer\",\"aud\":\"audience\"}}";
		string token = SecurityApi.JwtSign(valid, "secret");

		Assert.True(SecurityApi.JwtVerifyClaims(token, "secret", 0, "issuer", "audience").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(token, "secret", 0, "other", "audience").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(token, "secret", 0, "issuer", "other").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(token, "different", 0, "issuer", "audience").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(token, "secret", -1, "issuer", "audience").IsOk);
	}

	[Fact]
	public void Jwt_claims_reject_expired_and_not_yet_valid_tokens_but_honour_leeway()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		string expired = SecurityApi.JwtSign($"{{\"exp\":{now - 120}}}", "secret");
		string future = SecurityApi.JwtSign($"{{\"nbf\":{now + 120}}}", "secret");

		Assert.False(SecurityApi.JwtVerifyClaims(expired, "secret").IsOk);
		Assert.True(SecurityApi.JwtVerifyClaims(expired, "secret", 600).IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(future, "secret").IsOk);
		Assert.True(SecurityApi.JwtVerifyClaims(future, "secret", 600).IsOk);
	}

	[Fact]
	public void Jwt_claims_accept_an_audience_array_and_optional_claims()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		string multiple = SecurityApi.JwtSign(
			$"{{\"exp\":{now + 60},\"aud\":[\"other\",\"audience\"]}}", "secret");
		string withoutClaims = SecurityApi.JwtSign("""{"sub":"1"}""", "secret");

		Assert.True(SecurityApi.JwtVerifyClaims(multiple, "secret", 0, "", "audience").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(multiple, "secret", 0, "", "missing").IsOk);
		Assert.True(SecurityApi.JwtVerifyClaims(withoutClaims, "secret").IsOk);
	}

	[Fact]
	public void Jwt_claims_reject_malformed_payload_and_wrong_claim_types()
	{
		string arrayPayload = SecurityApi.JwtSign("[]", "secret");
		string stringExpiration = SecurityApi.JwtSign("""{"exp":"soon"}""", "secret");

		Assert.False(SecurityApi.JwtVerifyClaims(arrayPayload, "secret").IsOk);
		Assert.False(SecurityApi.JwtVerifyClaims(stringExpiration, "secret").IsOk);
	}

	[Fact]
	public void Jwt_sign_and_verify_accept_a_byte_secret()
	{
		KValue secret = Utf8Bytes("secret");
		string payload = """{"sub":"1"}""";
		string token = SecurityApi.JwtSign(payload, secret);

		Assert.Equal(SecurityApi.JwtSign(payload, "secret"), token);
		var verified = SecurityApi.JwtVerify(token, secret);
		Assert.True(verified.IsOk);
		Assert.Equal(payload, verified.Ok);
		Assert.False(SecurityApi.JwtVerify(token[..^1] + "x", secret).IsOk);
		Assert.True(SecurityApi.JwtVerifyClaims(token, secret).IsOk);
	}

	[Fact]
	public void Byte_key_overloads_match_the_string_versions()
	{
		byte[] key = Encoding.UTF8.GetBytes("Jefe");
		Assert.Equal(
			SecurityApi.HmacSha512("Jefe", "what do ya want for nothing?"),
			SecurityApi.HmacSha512(Bytes(key), "what do ya want for nothing?"));

		string blake2bKey = "key";
		Assert.Equal(
			SecurityApi.Blake2bKeyed(blake2bKey, "abc"),
			SecurityApi.Blake2bKeyed(Bytes(Encoding.UTF8.GetBytes(blake2bKey)), "abc"));

		byte[] blake3Key = Encoding.UTF8.GetBytes(new string('k', 32));
		Assert.Equal(
			SecurityApi.Blake3Keyed(new string('k', 32), "abc"),
			SecurityApi.Blake3Keyed(Bytes(blake3Key), "abc"));
	}

	[Fact]
	public void Byte_hmac_uses_the_raw_key_bytes()
	{
		byte[] key = [0, 255, 128, 7];
		string expected = Convert.ToHexStringLower(
			HMACSHA512.HashData(key, Encoding.UTF8.GetBytes("abc")));

		Assert.Equal(expected, SecurityApi.HmacSha512(Bytes(key), "abc"));
	}

	[Fact]
	public void Byte_aes_and_chacha_keys_round_trip()
	{
		byte[] aesKey = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15];
		var encrypted = SecurityApi.AesGcmEncrypt(Bytes(aesKey), "секрет");
		Assert.True(encrypted.IsOk);
		var decrypted = SecurityApi.AesGcmDecrypt(Bytes(aesKey), encrypted.Ok);
		Assert.True(decrypted.IsOk);
		Assert.Equal("секрет", decrypted.Ok);

		byte[] chachaKey = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
		var sealedText = SecurityApi.Chacha20Encrypt(Bytes(chachaKey), "text");
		Assert.True(sealedText.IsOk);
		var opened = SecurityApi.Chacha20Decrypt(Bytes(chachaKey), sealedText.Ok);
		Assert.True(opened.IsOk);
		Assert.Equal("text", opened.Ok);
	}

	[Fact]
	public void Byte_ed25519_seed_matches_the_base64_api()
	{
		string privateKey = SecurityApi.Ed25519Generate();
		KValue seed = Bytes(Convert.FromBase64String(privateKey));

		Assert.Equal(SecurityApi.Ed25519Public(privateKey), SecurityApi.Ed25519Public(seed));
		var signature = SecurityApi.Ed25519Sign(seed, "payload");
		Assert.True(signature.IsOk);
		Assert.True(SecurityApi.Ed25519Verify(
			SecurityApi.Ed25519Public(seed), "payload", signature.Ok));
	}

	[Fact]
	public void Byte_password_apis_round_trip_and_interoperate_with_string_records()
	{
		KValue password = Utf8Bytes("пароль");

		string argon = SecurityApi.Argon2idHash(password, 256, 2, 2);
		Assert.True(SecurityApi.Argon2idVerify(password, argon));
		Assert.True(SecurityApi.Argon2idVerify("пароль", argon));
		Assert.False(SecurityApi.Argon2idVerify(Utf8Bytes("wrong"), argon));

		string bcrypt = SecurityApi.BcryptHash(password, 4);
		Assert.StartsWith("$2b$04$", bcrypt);
		Assert.True(SecurityApi.BcryptVerify(password, bcrypt));
		Assert.True(SecurityApi.BcryptVerify("пароль", bcrypt));
		Assert.True(SecurityApi.BcryptVerify(
			password, SecurityApi.BcryptHash("пароль", 4)));
		Assert.False(SecurityApi.BcryptVerify(Utf8Bytes("wrong"), bcrypt));

		string pbkdf2 = CryptoApi.HashPassword(password);
		Assert.True(CryptoApi.VerifyPassword(password, pbkdf2));
		Assert.True(CryptoApi.VerifyPassword("пароль", pbkdf2));
		Assert.False(CryptoApi.VerifyPassword(Utf8Bytes("wrong"), pbkdf2));
	}

	[Fact]
	public void Byte_bcrypt_accepts_raw_bytes_that_are_not_utf8()
	{
		KValue password = Bytes(0xFF, 0x00, 0x80, 0x7F);
		string encoded = SecurityApi.BcryptHash(password, 4);

		Assert.True(SecurityApi.BcryptVerify(password, encoded));
		Assert.False(SecurityApi.BcryptVerify(Bytes(0xFF, 0x00, 0x80, 0x7E), encoded));
	}

	[Fact]
	public void Byte_bcrypt_matches_the_reference_encoding()
	{
		const string password = "password";
		string encoded = SecurityApi.BcryptHash(Utf8Bytes(password), 4);
		string saltPart = encoded.Substring(7, 22);
		const string bcryptAlphabet = "./ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
		Span<char> standard = stackalloc char[24];
		for (int index = 0; index < 22; index++)
			standard[index] = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"[bcryptAlphabet.IndexOf(saltPart[index])];
		standard[22] = '=';
		standard[23] = '=';
		byte[] salt = new byte[16];
		Assert.True(Convert.TryFromBase64Chars(standard, salt, out int length));
		Assert.Equal(16, length);

		string expected = Org.BouncyCastle.Crypto.Generators.OpenBsdBCrypt.Generate(
			"2b", password.ToCharArray(), salt, 4);
		Assert.Equal(expected, encoded);
		Assert.True(SecurityApi.BcryptVerify(Utf8Bytes(password), expected));
	}

	[Fact]
	public void Kern_resolves_byte_overloads_and_claims_verification()
	{
		const string source = """
			use kern.security.*
			use kern.crypto.*

			fun hmac_bytes() -> bool {
				var key = text.to_utf8("Jefe")
				security.hmac_sha512(key, "what do ya want for nothing?") ==
					security.hmac_sha512("Jefe", "what do ya want for nothing?")
			}

			fun aes_bytes() -> bool {
				var key = text.to_utf8("0123456789abcdef")
				match security.aes_gcm_encrypt(key, "секрет") {
					Ok(blob) => match security.aes_gcm_decrypt(key, blob) {
						Ok(text) => text == "секрет"
						Err(_) => false
					}
					Err(_) => false
				}
			}

			fun jwt_bytes() -> bool {
				var secret = text.to_utf8("secret")
				var token = security.jwt_sign("{\"sub\":\"1\"}", secret)
				match security.jwt_verify(token, secret) {
					Ok(payload) => payload == "{\"sub\":\"1\"}"
					Err(_) => false
				}
			}

			fun claims_bytes() -> bool {
				var secret = text.to_utf8("secret")
				var token = security.jwt_sign("{\"aud\":\"app\"}", secret)
				match security.jwt_verify_claims(token, secret, 0, "", "app") {
					Ok(_) => true
					Err(_) => false
				}
			}

			fun passwords_bytes() -> bool {
				var password = text.to_utf8("password")
				var bcrypt = security.bcrypt_hash(password, 4)
				var argon = security.argon2id_hash(password, 256, 2, 2)
				security.bcrypt_verify(password, bcrypt) &&
					security.argon2id_verify(password, argon)
			}

			fun pbkdf2_bytes() -> bool {
				var password = text.to_utf8("password")
				var hash = crypto.hash_password(password)
				crypto.verify_password(password, hash)
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "hmac_bytes"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "aes_bytes"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "jwt_bytes"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "claims_bytes"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "passwords_bytes"));
		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "pbkdf2_bytes"));
	}
}
