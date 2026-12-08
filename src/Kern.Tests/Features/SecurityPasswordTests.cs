using Kern.Runtime.Security;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

[Collection("timing")]
public sealed class SecurityPasswordTests
{
	// Векторы эталонной реализации Argon2 и тестов pyca/bcrypt.
	private const string Argon2idVector = "$argon2id$v=19$m=256,t=2,p=2$c29tZXNhbHQ$bQk8UB/VmZZF4Oo79iDXuL5/0ttZwg2f/5U52iv1cDc";
	private const string BcryptVector = "$2b$04$YYjtiq4Uh88yUsExO0RNTuEJ.tZlsONac16A8OcLHleWFjVawfGvO";

	[Fact]
	public void Argon2id_accepts_a_reference_phc_record_and_rejects_invalid_records()
	{
		Assert.True(SecurityApi.Argon2idVerify("password", Argon2idVector));
		Assert.False(SecurityApi.Argon2idVerify("wrong", Argon2idVector));
		Assert.False(SecurityApi.Argon2idVerify("password", Argon2idVector.Replace("m=256", "m=262145")));
		Assert.False(SecurityApi.Argon2idVerify("password", Argon2idVector.Replace("m=256", "m=15")));
		Assert.False(SecurityApi.Argon2idVerify("password", Argon2idVector.Replace("t=2", "t=11")));
		Assert.False(SecurityApi.Argon2idVerify("password", Argon2idVector.Replace("v=19", "v=16")));
		Assert.False(SecurityApi.Argon2idVerify("password", Argon2idVector + "="));
		Assert.Throws<KernPanic>(() => SecurityApi.Argon2idHash("password", 32, 2, 5));
	}

	[Fact]
	public void Argon2id_generates_unique_records_and_uses_the_documented_defaults()
	{
		const string password = "пароль🔐";
		string encoded = SecurityApi.Argon2idHash(password);
		Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=1$", encoded);
		Assert.True(SecurityApi.Argon2idVerify(password, encoded));
		Assert.NotEqual(SecurityApi.Argon2idHash(password, 256, 2, 2), SecurityApi.Argon2idHash(password, 256, 2, 2));
	}

	[Theory]
	[InlineData("2a")]
	[InlineData("2b")]
	[InlineData("2y")]
	public void Bcrypt_accepts_compatible_records_and_rejects_invalid_records(string version)
	{
		string encoded = BcryptVector.Replace("2b", version);
		Assert.True(SecurityApi.BcryptVerify("wT4fHJa2N9WSW", encoded));
		Assert.False(SecurityApi.BcryptVerify("wrong", encoded));
		Assert.False(SecurityApi.BcryptVerify("wT4fHJa2N9WSW", encoded.Replace("$04$", "$17$")));
		Assert.False(SecurityApi.BcryptVerify("wT4fHJa2N9WSW", encoded[..10] + "?" + encoded[11..]));
	}

	[Fact]
	public void Bcrypt_generates_unique_records_and_counts_utf8_bytes()
	{
		string password = new('я', 36);
		string encoded = SecurityApi.BcryptHash(password, 4);
		Assert.StartsWith("$2b$04$", encoded);
		Assert.True(SecurityApi.BcryptVerify(password, encoded));
		Assert.NotEqual(encoded, SecurityApi.BcryptHash(password, 4));
		Assert.StartsWith("$2b$12$", SecurityApi.BcryptHash(password));
		Assert.False(SecurityApi.BcryptVerify(password + "a", encoded));
		Assert.Throws<KernPanic>(() => SecurityApi.BcryptHash(password + "a", 4));
		Assert.Throws<KernPanic>(() => SecurityApi.BcryptHash("a\0b", 4));
		Assert.Throws<KernPanic>(() => SecurityApi.BcryptHash(password, 17));
	}

	[Fact]
	public void Kern_resolves_password_hashing_exports()
	{
		const string source = """
			use kern.security.*

			fun probe() -> bool {
				var argon = security.argon2id_hash("пароль", 256, 2, 2)
				var bcrypt = security.bcrypt_hash("пароль", 4)
				security.argon2id_verify("пароль", argon) &&
					security.bcrypt_verify("пароль", bcrypt)
			}
			""";

		Assert.Equal(KValue.Bool(true), StdPipeline.Run(source, "probe"));
	}
}
