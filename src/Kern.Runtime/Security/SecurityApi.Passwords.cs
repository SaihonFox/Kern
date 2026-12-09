using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace Kern.Runtime.Security;

public static partial class SecurityApi
{
	private const int PasswordSaltSize = 16;
	private const int MaxArgon2idRecordLength = 210;
	private const string Base64Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
	private const string BcryptAlphabet = "./ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

	/// <summary>Хеш Argon2id в формате PHC. По умолчанию 65536 КиБ, 3 прохода и 1 линия.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash(string password) => Argon2idHash(password, 65_536, 3, 1);

	/// <summary>Хеш Argon2id с заданной памятью в КиБ, числом проходов и линий.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash(string password, int memoryKib, int iterations, int parallelism)
	{
		if (!ValidArgon2idParameters(memoryKib, iterations, parallelism))
			throw new KernPanic("security.argon2id_hash: память 8 × parallelism..262144 КиБ, iterations 1..10, parallelism 1..4");

		byte[] salt = RandomNumberGenerator.GetBytes(PasswordSaltSize);
		byte[] hash = DeriveArgon2id(password, salt, 32, memoryKib, iterations, parallelism);
		try
		{
			return FormattableString.Invariant(
				$"$argon2id$v=19$m={memoryKib},t={iterations},p={parallelism}${UnpaddedBase64(salt)}${UnpaddedBase64(hash)}");
		}
		finally
		{
			CryptographicOperations.ZeroMemory(hash);
		}
	}

	/// <summary>Проверяет пароль по записи PHC Argon2id v=19. Некорректная запись даёт false.</summary>
	[KernMember]
	[KernName("argon2id_verify")]
	public static bool Argon2idVerify(string password, string encoded)
	{
		if (encoded.Length > MaxArgon2idRecordLength)
			return false;

		string[] parts = encoded.Split('$');
		if (parts.Length != 6 || parts[0].Length != 0 || parts[1] != "argon2id" || parts[2] != "v=19")
			return false;

		string[] parameters = parts[3].Split(',');
		if (parameters.Length != 3 ||
			!TryArgon2idParameter(parameters[0], "m=", out int memoryKib) ||
			!TryArgon2idParameter(parameters[1], "t=", out int iterations) ||
			!TryArgon2idParameter(parameters[2], "p=", out int parallelism) ||
			!ValidArgon2idParameters(memoryKib, iterations, parallelism))
			return false;

		if (!TryDecodePhcBase64(parts[4], 8, out byte[] salt) ||
			!TryDecodePhcBase64(parts[5], 16, out byte[] expected))
			return false;

		byte[] actual = DeriveArgon2id(password, salt, expected.Length, memoryKib, iterations, parallelism);
		try
		{
			return CryptographicOperations.FixedTimeEquals(actual, expected);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(actual);
		}
	}

	/// <summary>Хеш bcrypt со случайной солью и стоимостью 12.</summary>
	[KernMember]
	public static string BcryptHash(string password) => BcryptHash(password, 12);

	/// <summary>Хеш bcrypt в формате $2b$ с заданной стоимостью 4..16.</summary>
	[KernMember]
	public static string BcryptHash(string password, int cost)
	{
		if (cost is < 4 or > 16)
			throw new KernPanic("security.bcrypt_hash: cost должен быть 4..16");
		if (!ValidBcryptPassword(password))
			throw new KernPanic("security.bcrypt_hash: пароль должен быть не длиннее 72 байт UTF-8 и не содержать NUL");

		return FormatBcrypt("2b", password, RandomNumberGenerator.GetBytes(PasswordSaltSize), cost);
	}

	/// <summary>Проверяет пароль по записи bcrypt 2a, 2b или 2y со стоимостью 4..16.</summary>
	[KernMember]
	public static bool BcryptVerify(string password, string encoded)
	{
		if (encoded.Length != 60 || encoded[0] != '$' || encoded[3] != '$' || encoded[6] != '$' ||
			!int.TryParse(encoded.AsSpan(4, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int cost) ||
			cost is < 4 or > 16 || !ValidBcryptPassword(password))
			return false;

		string version = encoded.Substring(1, 2);
		if (version is not ("2a" or "2b" or "2y") || encoded.AsSpan(7).ContainsAnyExcept(BcryptAlphabet))
			return false;

		// Азбуки bcrypt и обычного Base64 упорядочены по-разному.
		Span<char> saltText = stackalloc char[24];
		for (int index = 0; index < 22; index++)
			saltText[index] = Base64Alphabet[BcryptAlphabet.IndexOf(encoded[7 + index])];
		saltText[22..].Fill('=');
		var salt = new byte[PasswordSaltSize];
		if (!Convert.TryFromBase64Chars(saltText, salt, out int length) || length != salt.Length)
			return false;

		string actual = FormatBcrypt(version, password, salt, cost);
		return CryptographicOperations.FixedTimeEquals(MemoryMarshal.AsBytes(actual.AsSpan()), MemoryMarshal.AsBytes(encoded.AsSpan()));
	}

	private static bool ValidArgon2idParameters(int memoryKib, int iterations, int parallelism) =>
		parallelism is >= 1 and <= 4 && iterations is >= 1 and <= 10 &&
		memoryKib >= 8 * parallelism && memoryKib <= 262_144;

	private static bool TryArgon2idParameter(string text, string prefix, out int value)
	{
		value = 0;
		if (!text.StartsWith(prefix, StringComparison.Ordinal))
			return false;

		ReadOnlySpan<char> digits = text.AsSpan(prefix.Length);
		return !digits.ContainsAnyExceptInRange('0', '9') &&
			int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
	}

	private static bool TryDecodePhcBase64(string text, int minLength, out byte[] bytes)
	{
		bytes = [];
		if (text.Length > 86 || text.Length % 4 == 1 || text.AsSpan().ContainsAnyExcept(Base64Alphabet))
			return false;

		Span<char> padded = stackalloc char[88];
		text.CopyTo(padded);
		int paddedLength = (text.Length + 3) & ~3;
		padded[text.Length..paddedLength].Fill('=');
		Span<byte> buffer = stackalloc byte[64];
		if (!Convert.TryFromBase64Chars(padded[..paddedLength], buffer, out int length) || length < minLength)
			return false;

		bytes = buffer[..length].ToArray();
		return UnpaddedBase64(bytes) == text;
	}

	private static string UnpaddedBase64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=');

	private static byte[] DeriveArgon2id(string password, byte[] salt, int hashLength, int memoryKib, int iterations, int parallelism)
	{
		var builder = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
			.WithVersion(Argon2Parameters.Version13)
			.WithSalt(salt)
			.WithMemoryAsKB(memoryKib)
			.WithIterations(iterations)
			.WithParallelism(parallelism);
		var generator = new Argon2BytesGenerator();
		generator.Init(builder.Build());

		byte[] input = Utf8.GetBytes(password);
		try
		{
			var hash = new byte[hashLength];
			generator.GenerateBytes(input, hash);
			return hash;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(input);
		}
	}

	private static bool ValidBcryptPassword(string password) =>
		!password.Contains('\0') && Utf8.GetByteCount(password) <= 72;

	private static string FormatBcrypt(string version, string password, byte[] salt, int cost)
	{
		char[] input = password.ToCharArray();
		try
		{
			return OpenBsdBCrypt.Generate(version, input, salt, cost);
		}
		finally
		{
			Array.Clear(input);
		}
	}
}
