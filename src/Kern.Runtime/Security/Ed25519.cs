using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Rfc8032 = Org.BouncyCastle.Math.EC.Rfc8032.Ed25519;

namespace Kern.Runtime.Security;

internal static class Ed25519
{
	public static byte[] GenerateSeed() => RandomNumberGenerator.GetBytes(Ed25519PrivateKeyParameters.KeySize);

	public static byte[] PublicKey(byte[] seed) =>
		new Ed25519PrivateKeyParameters(seed, 0).GeneratePublicKey().GetEncoded();

	public static byte[] Sign(byte[] seed, byte[] message)
	{
		var signer = new Ed25519Signer();
		signer.Init(true, new Ed25519PrivateKeyParameters(seed, 0));
		signer.BlockUpdate(message, 0, message.Length);
		return signer.GenerateSignature();
	}

	public static bool Verify(byte[] publicKey, byte[] message, byte[] signature)
	{
		if (publicKey.Length != Ed25519PublicKeyParameters.KeySize || signature.Length != Rfc8032.SignatureSize)
			return false;

		var point = Rfc8032.ValidatePublicKeyFullExport(publicKey, 0);
		if (point is null)
			return false;

		var signer = new Ed25519Signer();
		signer.Init(false, new Ed25519PublicKeyParameters(point));
		signer.BlockUpdate(message, 0, message.Length);
		return signer.VerifySignature(signature);
	}
}
