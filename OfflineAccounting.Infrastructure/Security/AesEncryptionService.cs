using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using OfflineAccounting.Application.Interfaces.Services;

namespace OfflineAccounting.Infrastructure.Security
{
    public class AesEncryptionService : IEncryptionService
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        // In a real production app, this key should come from a secure vault or HSM.
        // For this offline app, we'll derive it from a machine-specific secret or a hardcoded pepper for now.
        private static readonly string _simpleKey = "OffLineAcc_2024_Secur1ty_P@ss!";

        public AesEncryptionService()
        {
            using (var deriveBytes = new Rfc2898DeriveBytes(_simpleKey, Encoding.UTF8.GetBytes("Salt_12345678"), 10000, HashAlgorithmName.SHA256))
            {
                _key = deriveBytes.GetBytes(32); // 256 bits
                _iv = deriveBytes.GetBytes(16);  // 128 bits
            }
        }

        public async Task<byte[]> EncryptAsync(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = _key;
                aes.IV = _iv;

                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        await cs.WriteAsync(data, 0, data.Length);
                    }
                    return ms.ToArray();
                }
            }
        }

        public async Task<byte[]> DecryptAsync(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = _key;
                aes.IV = _iv;

                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream(data))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var resultMs = new MemoryStream())
                {
                    await cs.CopyToAsync(resultMs);
                    return resultMs.ToArray();
                }
            }
        }

        public async Task EncryptFileAsync(string sourcePath, string destPath)
        {
            var data = await File.ReadAllBytesAsync(sourcePath);
            var encrypted = await EncryptAsync(data);
            await File.WriteAllBytesAsync(destPath, encrypted);
        }

        public async Task DecryptFileAsync(string sourcePath, string destPath)
        {
            var data = await File.ReadAllBytesAsync(sourcePath);
            var decrypted = await DecryptAsync(data);
            await File.WriteAllBytesAsync(destPath, decrypted);
        }
    }
}
