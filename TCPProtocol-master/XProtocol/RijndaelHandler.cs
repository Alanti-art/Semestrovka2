using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace XProtocol
{
    public static class RijndaelHandler
    {
        private const int Keysize = 256;
        private const int DerivationIterations = 1000;

        private const int SaltSize = 32;
        private const int IvSize = 16;

        public static byte[] Encrypt(byte[] data, string passPhrase)
        {
            var saltStringBytes = GenerateRandomEntropy(SaltSize);
            var ivStringBytes = GenerateRandomEntropy(IvSize);

            using (var password = new Rfc2898DeriveBytes(
                       passPhrase, saltStringBytes, DerivationIterations, HashAlgorithmName.SHA256))
            {
                var keyBytes = password.GetBytes(Keysize / 8);

                using (var symmetricKey = Aes.Create())
                {
                    symmetricKey.BlockSize = 128;
                    symmetricKey.Mode = CipherMode.CBC;
                    symmetricKey.Padding = PaddingMode.PKCS7;

                    using (var encryptor = symmetricKey.CreateEncryptor(keyBytes, ivStringBytes))
                    using (var memoryStream = new MemoryStream())
                    {
                        using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                        {
                            cryptoStream.Write(data, 0, data.Length);
                            cryptoStream.FlushFinalBlock();
                        }

                        return saltStringBytes
                            .Concat(ivStringBytes)
                            .Concat(memoryStream.ToArray())
                            .ToArray();
                    }
                }
            }
        }

        public static byte[] Decrypt(byte[] data, string passPhrase)
        {
            var saltStringBytes = data.Take(SaltSize).ToArray();
            var ivStringBytes = data.Skip(SaltSize).Take(IvSize).ToArray();
            var cipherTextBytes = data.Skip(SaltSize + IvSize).ToArray();

            using (var password = new Rfc2898DeriveBytes(
                       passPhrase, saltStringBytes, DerivationIterations, HashAlgorithmName.SHA256))
            {
                var keyBytes = password.GetBytes(Keysize / 8);

                using (var symmetricKey = Aes.Create())
                {
                    symmetricKey.BlockSize = 128;
                    symmetricKey.Mode = CipherMode.CBC;
                    symmetricKey.Padding = PaddingMode.PKCS7;

                    using (var decryptor = symmetricKey.CreateDecryptor(keyBytes, ivStringBytes))
                    using (var memoryStream = new MemoryStream(cipherTextBytes))
                    using (var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read))
                    using (var result = new MemoryStream())
                    {
                        cryptoStream.CopyTo(result);
                        return result.ToArray();
                    }
                }
            }
        }

        private static byte[] GenerateRandomEntropy(int size)
        {
            var randomBytes = new byte[size];
            RandomNumberGenerator.Fill(randomBytes);
            return randomBytes;
        }
    }
}
