using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IEncryptionService
    {
        Task<byte[]> EncryptAsync(byte[] data);
        Task<byte[]> DecryptAsync(byte[] data);
        Task EncryptFileAsync(string sourcePath, string destPath);
        Task DecryptFileAsync(string sourcePath, string destPath);
    }
}
