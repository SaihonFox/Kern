using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Kern.Binding.Attributes;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace Kern.Runtime.Security;

public static partial class SecurityApi
{
	private const int PasswordSaltSize = 16;
	private const int MaxArgon2idRecordLength = 210;
	private const int MaxBcryptPasswordBytes = 72;
	private const string Base64Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
	private const string BcryptAlphabet = "./ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

	/// <summary>Хеш Argon2id в формате PHC. По умолчанию 65536 КиБ, 3 прохода и 1 линия.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash(string password)
	{
		byte[] passwordBytes = Utf8.GetBytes(password);
		try
		{
			return Argon2idHashCore(passwordBytes, 65_536, 3, 1);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary>Хеш Argon2id с заданной памятью в КиБ, числом проходов и линий.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash(string password, int memoryKib, int iterations, int parallelism)
	{
		byte[] passwordBytes = Utf8.GetBytes(password);
		try
		{
			return Argon2idHashCore(passwordBytes, memoryKib, iterations, parallelism);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary><c>argon2id_hash(password: collection&lt;u8&gt;)</c>: пароль уже в байтах.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash([KernParameterType("collection<u8>")] KValue password)
	{
		byte[] passwordBytes = ByteArguments.From(password, "security.argon2id_hash");
		try
		{
			return Argon2idHashCore(passwordBytes, 65_536, 3, 1);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary><c>argon2id_hash(password: collection&lt;u8&gt;, memory, iterations, parallelism)</c>.</summary>
	[KernMember]
	[KernName("argon2id_hash")]
	public static string Argon2idHash(
		[KernParameterType("collection<u8>")] KValue password,
		int memoryKib,
		int iterations,
		int parallelism)
	{
		byte[] passwordBytes = ByteArguments.From(password, "security.argon2id_hash");
		try
		{
			return Argon2idHashCore(passwordBytes, memoryKib, iterations, parallelism);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	private static string Argon2idHashCore(
		byte[] password,
		int memoryKib,
		int iterations,
		int parallelism)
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
		byte[] passwordBytes = Utf8.GetBytes(password);
		try
		{
			return Argon2idVerifyCore(passwordBytes, encoded);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary><c>argon2id_verify(password: collection&lt;u8&gt;, encoded)</c>.</summary>
	[KernMember]
	[KernName("argon2id_verify")]
	public static bool Argon2idVerify(
		[KernParameterType("collection<u8>")] KValue password,
		string encoded)
	{
		byte[] passwordBytes = ByteArguments.From(password, "security.argon2id_verify");
		try
		{
			return Argon2idVerifyCore(passwordBytes, encoded);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	private static bool Argon2idVerifyCore(byte[] password, string encoded)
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
		if (!ValidBcryptPassword(password))
			throw new KernPanic("security.bcrypt_hash: пароль должен быть не длиннее 72 байт UTF-8 и не содержать NUL");

		byte[] passwordBytes = Utf8.GetBytes(password);
		try
		{
			return BcryptHashBytes(passwordBytes, cost);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary><c>bcrypt_hash(password: collection&lt;u8&gt;)</c>: пароль уже в байтах.</summary>
	[KernMember]
	public static string BcryptHash([KernParameterType("collection<u8>")] KValue password) =>
		BcryptHash(password, 12);

	/// <summary><c>bcrypt_hash(password: collection&lt;u8&gt;, cost)</c>.</summary>
	[KernMember]
	public static string BcryptHash([KernParameterType("collection<u8>")] KValue password, int cost)
	{
		byte[] passwordBytes = ByteArguments.From(password, "security.bcrypt_hash");
		try
		{
			return BcryptHashBytes(passwordBytes, cost);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	private static string BcryptHashBytes(byte[] password, int cost)
	{
		if (cost is < 4 or > 16)
			throw new KernPanic("security.bcrypt_hash: cost должен быть 4..16");
		if (password.Length > MaxBcryptPasswordBytes)
			throw new KernPanic("security.bcrypt_hash: пароль должен быть не длиннее 72 байт");

		byte[] salt = RandomNumberGenerator.GetBytes(PasswordSaltSize);
		byte[] hash = BCrypt.Generate(password, salt, cost, addTerminator: true);
		try
		{
			return $"$2b${cost.ToString("D2", CultureInfo.InvariantCulture)}" +
				$"${BcryptEncode(salt, salt: true)}{BcryptEncode(hash, salt: false)}";
		}
		finally
		{
			CryptographicOperations.ZeroMemory(hash);
		}
	}

	/// <summary>Проверяет пароль по записи bcrypt 2a, 2b или 2y со стоимостью 4..16.</summary>
	[KernMember]
	public static bool BcryptVerify(string password, string encoded)
	{
		if (!ValidBcryptPassword(password))
			return false;

		byte[] passwordBytes = Utf8.GetBytes(password);
		try
		{
			return BcryptVerifyBytes(passwordBytes, encoded);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	/// <summary><c>bcrypt_verify(password: collection&lt;u8&gt;, encoded)</c>.</summary>
	[KernMember]
	public static bool BcryptVerify(
		[KernParameterType("collection<u8>")] KValue password,
		string encoded)
	{
		byte[] passwordBytes = ByteArguments.From(password, "security.bcrypt_verify");
		try
		{
			return BcryptVerifyBytes(passwordBytes, encoded);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(passwordBytes);
		}
	}

	private static bool BcryptVerifyBytes(byte[] password, string encoded)
	{
		if (password.Length > MaxBcryptPasswordBytes ||
			!TryParseBcrypt(encoded, out string version, out int cost, out byte[] salt))
			return false;

		byte[] hash = BCrypt.Generate(password, salt, cost, addTerminator: true);
		try
		{
			string actual = $"${version}${cost.ToString("D2", CultureInfo.InvariantCulture)}" +
				$"${BcryptEncode(salt, salt: true)}{BcryptEncode(hash, salt: false)}";
			return CryptographicOperations.FixedTimeEquals(
				MemoryMarshal.AsBytes(actual.AsSpan()),
				MemoryMarshal.AsBytes(encoded.AsSpan()));
		}
		finally
		{
			CryptographicOperations.ZeroMemory(hash);
		}
	}

	private static bool TryParseBcrypt(
		string encoded,
		out string version,
		out int cost,
		out byte[] salt)
	{
		version = "";
		cost = 0;
		salt = [];
		if (encoded.Length != 60 || encoded[0] != '$' || encoded[3] != '$' || encoded[6] != '$' ||
			!int.TryParse(encoded.AsSpan(4, 2), NumberStyles.None, CultureInfo.InvariantCulture, out cost) ||
			cost is < 4 or > 16)
			return false;

		version = encoded.Substring(1, 2);
		if (version is not ("2a" or "2b" or "2y") || encoded.AsSpan(7).ContainsAnyExcept(BcryptAlphabet))
			return false;

		// Азбуки bcrypt и обычного Base64 упорядочены по-разному.
		Span<char> saltText = stackalloc char[24];
		for (int index = 0; index < 22; index++)
			saltText[index] = Base64Alphabet[BcryptAlphabet.IndexOf(encoded[7 + index])];
		saltText[22..].Fill('=');
		salt = new byte[PasswordSaltSize];
		return Convert.TryFromBase64Chars(saltText, salt, out int length) && length == salt.Length;
	}

	/// <summary>Bcrypt-base64 без паддинга: 16 байт соли → 22 символа, 24 байта хеша → 31.</summary>
	private static string BcryptEncode(byte[] data, bool salt)
	{
		byte[] buffer = salt ? [.. data, 0, 0] : [.. data];
		if (!salt)
			buffer[^1] = 0;

		var text = new StringBuilder(32);
		for (int index = 0; index < buffer.Length; index += 3)
		{
			uint first = buffer[index];
			uint second = buffer[index + 1];
			uint third = buffer[index + 2];
			text.Append(BcryptAlphabet[(int)(first >> 2)]);
			text.Append(BcryptAlphabet[(int)(((first << 4) | (second >> 4)) & 0x3f)]);
			text.Append(BcryptAlphabet[(int)(((second << 2) | (third >> 6)) & 0x3f)]);
			text.Append(BcryptAlphabet[(int)(third & 0x3f)]);
		}

		return salt ? text.ToString(0, 22) : text.ToString(0, text.Length - 1);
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

	private static byte[] DeriveArgon2id(
		byte[] password,
		byte[] salt,
		int hashLength,
		int memoryKib,
		int iterations,
		int parallelism)
	{
		var builder = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
			.WithVersion(Argon2Parameters.Version13)
			.WithSalt(salt)
			.WithMemoryAsKB(memoryKib)
			.WithIterations(iterations)
			.WithParallelism(parallelism);
		var generator = new Argon2BytesGenerator();
		generator.Init(builder.Build());

		var hash = new byte[hashLength];
		generator.GenerateBytes(password, hash);
		return hash;
	}

	private static bool ValidBcryptPassword(string password) =>
		!password.Contains('\0') && Utf8.GetByteCount(password) <= MaxBcryptPasswordBytes;
}
