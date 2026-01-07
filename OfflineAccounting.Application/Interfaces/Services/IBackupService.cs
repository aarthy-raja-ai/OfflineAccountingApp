using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IBackupService
    {
        Task<string> CreateBackupAsync(string? destinationPath = null);
        Task<bool> RestoreBackupAsync(string backupPath);
        void SetAutoBackup(bool enabled);
        bool IsAutoBackupEnabled();
        string GetDefaultBackupPath();
    }
}
