using System.Text;
using Kern.Binding.Resolution;
using Kern.Runtime.Security;
using Kern.Tests.Features.Support;
using Kern.Vm.Execution;
using Kern.Vm.Values;
using Xunit;

namespace Kern.Tests.Features;

/// <summary>
/// BLAKE3 (официальные тест-векторы, keyed-режим, XOF) и Ed25519 (RFC 8032).
/// </summary>
[Collection("timing")]
public sealed class SecurityBlake3Ed25519Tests
{
	private const string Blake3Key = "whats the Elvish word for friend";

	[Fact]
	public void Blake3_matches_official_vectors()
	{
		var cases = new (int Length, string Hash)[]
		{
			(0, "af1349b9f5f9a1a6a0404dea36dcc9499bcb25c9adc112b7cc9a93cae41f3262e00f03e7b69af26b7faaf09fcd333050338ddfe085b8cc869ca98b206c08243a26f5487789e8f660afe6c99ef9e0c52b92e7393024a80459cf91f476f9ffdbda7001c22e159b402631f277ca96f2defdf1078282314e763699a31c5363165421cce14d"),
			(1, "2d3adedff11b61f14c886e35afa036736dcd87a74d27b5c1510225d0f592e213c3a6cb8bf623e20cdb535f8d1a5ffb86342d9c0b64aca3bce1d31f60adfa137b358ad4d79f97b47c3d5e79f179df87a3b9776ef8325f8329886ba42f07fb138bb502f4081cbcec3195c5871e6c23e2cc97d3c69a613eba131e5f1351f3f1da786545e5"),
			(3, "e1be4d7a8ab5560aa4199eea339849ba8e293d55ca0a81006726d184519e647f5b49b82f805a538c68915c1ae8035c900fd1d4b13902920fd05e1450822f36de9454b7e9996de4900c8e723512883f93f4345f8a58bfe64ee38d3ad71ab027765d25cdd0e448328a8e7a683b9a6af8b0af94fa09010d9186890b096a08471e4230a134"),
			(64, "4eed7141ea4a5cd4b788606bd23f46e212af9cacebacdc7d1f4c6dc7f2511b98fc9cc56cb831ffe33ea8e7e1d1df09b26efd2767670066aa82d023b1dfe8ab1b2b7fbb5b97592d46ffe3e05a6a9b592e2949c74160e4674301bc3f97e04903f8c6cf95b863174c33228924cdef7ae47559b10b294acd660666c4538833582b43f82d74"),
			(1023, "10108970eeda3eb932baac1428c7a2163b0e924c9a9e25b35bba72b28f70bd11a182d27a591b05592b15607500e1e8dd56bc6c7fc063715b7a1d737df5bad3339c56778957d870eb9717b57ea3d9fb68d1b55127bba6a906a4a24bbd5acb2d123a37b28f9e9a81bbaae360d58f85e5fc9d75f7c370a0cc09b6522d9c8d822f2f28f485"),
			(1024, "42214739f095a406f3fc83deb889744ac00df831c10daa55189b5d121c855af71cf8107265ecdaf8505b95d8fcec83a98a6a96ea5109d2c179c47a387ffbb404756f6eeae7883b446b70ebb144527c2075ab8ab204c0086bb22b7c93d465efc57f8d917f0b385c6df265e77003b85102967486ed57db5c5ca170ba441427ed9afa684e"),
			(1025, "d00278ae47eb27b34faecf67b4fe263f82d5412916c1ffd97c8cb7fb814b8444f4c4a22b4b399155358a994e52bf255de60035742ec71bd08ac275a1b51cc6bfe332b0ef84b409108cda080e6269ed4b3e2c3f7d722aa4cdc98d16deb554e5627be8f955c98e1d5f9565a9194cad0c4285f93700062d9595adb992ae68ff12800ab67a"),
		};

		foreach ((int length, string expected) in cases)
			Assert.Equal(expected, Convert.ToHexStringLower(Blake3Hash.Hash(Pattern(length), expected.Length / 2)));
	}

	[Fact]
	public void Blake3_keyed_matches_official_vectors()
	{
		byte[] key = Encoding.ASCII.GetBytes(Blake3Key);
		Assert.Equal(
			"92b2b75604ed3c761f9d6f62392c8a9227ad0ea3f09573e783f1498a4ed60d26b18171a2f22a4b94822c701f107153dba24918c4bae4d2945c20ece13387627d3b73cbf97b797d5e59948c7ef788f54372df45e45e4293c7dc18c1d41144a9758be58960856be1eabbe22c2653190de560ca3b2ac4aa692a9210694254c371e851bc8f",
			Convert.ToHexStringLower(Blake3Hash.Hash(Pattern(0), 131, key)));
		Assert.Equal(
			"357dc55de0c7e382c900fd6e320acc04146be01db6a8ce7210b7189bd664ea69362396b77fdc0d2634a552970843722066c3c15902ae5097e00ff53f1e116f1cd5352720113a837ab2452cafbde4d54085d9cf5d21ca613071551b25d52e69d6c81123872b6f19cd3bc1333edf0c52b94de23ba772cf82636cff4542540a7738d5b930",
			Convert.ToHexStringLower(Blake3Hash.Hash(Pattern(1025), 131, key)));
	}

	[Fact]
	public void Blake3_api_uses_hex_and_validates_the_size_and_key()
	{
		Assert.Equal(64, SecurityApi.Blake3("abc").Length);
		Assert.Equal(128, SecurityApi.Blake3("abc", 64).Length);
		Assert.NotEqual(SecurityApi.Blake3("abc"), SecurityApi.Blake3Keyed(new string('k', 32), "abc"));
		Assert.Throws<KernPanic>(() => SecurityApi.Blake3Keyed("short", "abc"));
		Assert.Throws<KernPanic>(() => SecurityApi.Blake3("abc", 0));
	}

	[Fact]
	public void Ed25519_matches_rfc_8032_vectors()
	{
		var cases = new (string Seed, string Public, string Message, string Signature)[]
		{
			("9d61b19deffd5a60ba844af492ec2cc44449c5697b326919703bac031cae7f60",
				"d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a",
				"",
				"e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e065224901555fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b"),
			("4ccd089b28ff96da9db6c346ec114e0f5b8a319f35aba624da8cf6ed4fb8a6fb",
				"3d4017c3e843895a92b70aa74d1b7ebc9c982ccf2ec4968cc0cd55f12af4660c",
				"72",
				"92a009a9f0d4cab8720e820b5f642540a2b27b5416503f8fb3762223ebdb69da085ac1e43e15996e458f3613d0f11d8c387b2eaeb4302aeeb00d291612bb0c00"),
			("c5aa8df43f9f837bedb7442f31dcb7b166d38535076f094b85ce3a2e0b4458f7",
				"fc51cd8e6218a1a38da47ed00230f0580816ed13ba3303ac5deb911548908025",
				"af82",
				"6291d657deec24024827e69c3abe01a30ce548a284743a445e3680d7db5ac3ac18ff9b538d16f290ae67f760984dc6594a7c15e9716ed28dc027beceea1ec40a"),
			("833fe62409237b9d62ec77587520911e9a759cec1d19755b7da901b96dca3d42",
				"ec172b93ad5e563bf4932c70e1245034c35467ef2efd4d64ebf819683467e2bf",
				"ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f",
				"dc2a4459e7369633a52b1bf277839a00201009a3efbf3ecb69bea2186c26b58909351fc9ac90b3ecfdfbc7c66431e0303dca179c138ac17ad9bef1177331a704"),
		};

		foreach ((string seedHex, string publicHex, string messageHex, string signatureHex) in cases)
		{
			byte[] seed = Convert.FromHexString(seedHex);
			byte[] message = Convert.FromHexString(messageHex);
			byte[] publicKey = Convert.FromHexString(publicHex);
			byte[] signature = Convert.FromHexString(signatureHex);
			Assert.Equal(publicHex, Convert.ToHexStringLower(Ed25519.PublicKey(seed)));
			Assert.Equal(signatureHex, Convert.ToHexStringLower(Ed25519.Sign(seed, message)));
			Assert.True(Ed25519.Verify(publicKey, message, signature));
			if (message.Length > 0)
			{
				byte[] tampered = (byte[])message.Clone();
				tampered[0] ^= 1;
				Assert.False(Ed25519.Verify(publicKey, tampered, signature));
			}
		}
	}

	[Fact]
	public void Ed25519_api_round_trips_and_rejects_bad_input()
	{
		string privateKey = SecurityApi.Ed25519Generate();
		string publicKey = SecurityApi.Ed25519Public(privateKey);
		var signature = SecurityApi.Ed25519Sign(privateKey, "payload");
		Assert.True(signature.IsOk);
		Assert.True(SecurityApi.Ed25519Verify(publicKey, "payload", signature.Ok));
		Assert.False(SecurityApi.Ed25519Verify(publicKey, "other", signature.Ok));
		Assert.False(SecurityApi.Ed25519Sign("not-base64", "payload").IsOk);
		Assert.False(SecurityApi.Ed25519Verify("not-base64", "payload", signature.Ok));
	}

	[Fact]
	public void Ed25519_rejects_the_identity_key_and_a_forged_signature()
	{
		var identity = new byte[32];
		var signature = new byte[64];
		identity[0] = signature[0] = 1;
		Assert.False(Ed25519.Verify(identity, [], signature));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Kern_resolves_hashing_and_signing_exports(bool interpretOnly)
	{
		const string source = """
			use kern.security.*

			fun probe() -> bool {
				var seed = security.ed25519_generate()
				var key = security.ed25519_public(seed)
				match security.ed25519_sign(seed, "данные") {
					Ok(signature) => security.ed25519_verify(key, "данные", signature) &&
						security.blake3("") == "af1349b9f5f9a1a6a0404dea36dcc9499bcb25c9adc112b7cc9a93cae41f3262" &&
						security.random_bytes(16).len == 16
					Err(_) => false
				}
			}

			fun invalid_seed() -> bool
				match security.ed25519_sign("invalid", "данные") {
					Ok(_) => false
					Err(message) => message.len > 0
				}
			""";

		var catalog = StdPipeline.Catalog();
		var interpreter = new Interpreter(StdPipeline.Compile(source, catalog).Module,
			new NativeResolver(catalog, interpretOnly: interpretOnly));
		Assert.Equal(KValue.Bool(true), interpreter.Run("probe"));
		Assert.Equal(KValue.Bool(true), interpreter.Run("invalid_seed"));
	}

	private static byte[] Pattern(int length)
	{
		var bytes = new byte[length];
		for (var index = 0; index < length; index++)
			bytes[index] = (byte)(index % 251);
		return bytes;
	}
}
