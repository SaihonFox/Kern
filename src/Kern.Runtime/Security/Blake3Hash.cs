using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Parameters;

namespace Kern.Runtime.Security;

internal static class Blake3Hash
{
	public static byte[] Hash(byte[] input, int outputLength, byte[]? key = null)
	{
		var digest = new Blake3Digest();
		if (key is not null)
		{
			Blake3Parameters parameters = Blake3Parameters.Key(key);
			try
			{
				digest.Init(parameters);
			}
			finally
			{
				parameters.ClearKey();
			}
		}

		digest.BlockUpdate(input, 0, input.Length);
		var output = new byte[outputLength];
		digest.OutputFinal(output, 0, output.Length);
		return output;
	}
}
