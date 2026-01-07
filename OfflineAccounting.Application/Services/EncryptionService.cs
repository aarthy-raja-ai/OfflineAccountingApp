using System.Security.Cryptography;

namespace OfflineAccounting.Application.Services;

public interface IEncryptionService
{
    Task<EncryptResult> EncryptFileAsync(string inputPath, string outputPath, string password);
    Task<DecryptResult> DecryptFileAsync(string inputPath, string outputPath, string password);
}

public record EncryptResult(bool Success, string Message, long EncryptedSize = 0);
public record DecryptResult(bool Success, string Message, long DecryptedSize = 0);

public class EncryptionService : IEncryptionService
{
    private const int KeySize = 256;
    private const int SaltSize = 32;
    private const int NonceSize = 12; // GCM nonce size
    private const int TagSize = 16; // GCM tag size
    private const int Iterations = 100000; // PBKDF2 iterations

    public async Task<EncryptResult> EncryptFileAsync(string inputPath, string outputPath, string password)
    {
        try
        {
            if (!File.Exists(inputPath))
                return new EncryptResult(false, "Input file not found");

            if (string.IsNullOrWhiteSpace(password))
                return new EncryptResult(false, "Password cannot be empty");

            // Generate random salt and nonce
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);

            // Derive key from password using PBKDF2
            byte[] key = DeriveKey(password, salt);

            // Read input file
            byte[] plaintext = await File.ReadAllBytesAsync(inputPath);

            // Encrypt using AES-GCM
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagSize];

            using (var aes = new AesGcm(key, TagSize))
            {
                aes.Encrypt(nonce, plaintext, ciphertext, tag);
            }

            // Write encrypted file: [salt][nonce][tag][ciphertext]
            using (var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            using (var writer = new BinaryWriter(outputStream))
            {
                writer.Write(salt);
                writer.Write(nonce);
                writer.Write(tag);
                writer.Write(ciphertext);
            }

            var fileInfo = new FileInfo(outputPath);
            return new EncryptResult(true, "File encrypted successfully", fileInfo.Length);
        }
        catch (Exception ex)
        {
            return new EncryptResult(false, $"Encryption failed: {ex.Message}");
        }
    }

    public async Task<DecryptResult> DecryptFileAsync(string inputPath, string outputPath, string password)
    {
        try
        {
            if (!File.Exists(inputPath))
                return new DecryptResult(false, "Input file not found");

            if (string.IsNullOrWhiteSpace(password))
                return new DecryptResult(false, "Password cannot be empty");

            // Read encrypted file
            byte[] encryptedData = await File.ReadAllBytesAsync(inputPath);

            if (encryptedData.Length < SaltSize + NonceSize + TagSize)
                return new DecryptResult(false, "Invalid encrypted file format");

            // Extract components
            byte[] salt = new byte[SaltSize];
            byte[] nonce = new byte[NonceSize];
            byte[] tag = new byte[TagSize];
            byte[] ciphertext = new byte[encryptedData.Length - SaltSize - NonceSize - TagSize];

            Buffer.BlockCopy(encryptedData, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(encryptedData, SaltSize, nonce, 0, NonceSize);
            Buffer.BlockCopy(encryptedData, SaltSize + NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(encryptedData, SaltSize + NonceSize + TagSize, ciphertext, 0, ciphertext.Length);

            // Derive key from password
            byte[] key = DeriveKey(password, salt);

            // Decrypt using AES-GCM
            byte[] plaintext = new byte[ciphertext.Length];

            using (var aes = new AesGcm(key, TagSize))
            {
                aes.Decrypt(nonce, ciphertext, tag, plaintext);
            }

            // Write decrypted file
            await File.WriteAllBytesAsync(outputPath, plaintext);

            var fileInfo = new FileInfo(outputPath);
            return new DecryptResult(true, "File decrypted successfully", fileInfo.Length);
        }
        catch (CryptographicException)
        {
            return new DecryptResult(false, "Decryption failed: Invalid password or corrupted file");
        }
        catch (Exception ex)
        {
            return new DecryptResult(false, $"Decryption failed: {ex.Message}");
        }
    }

    private byte[] DeriveKey(string password, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeySize / 8);
    }
}
