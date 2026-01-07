using OfflineAccounting.Application.Interfaces.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class BackupService : IBackupService
    {
        private readonly string _dbPath;
        private readonly string _backupFolder;
        private bool _autoBackupEnabled = true;

        public BackupService()
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfflineAccounting.db");
            _backupFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backups");
            
            if (!Directory.Exists(_backupFolder))
            {
                Directory.CreateDirectory(_backupFolder);
            }
        }

        public string GetDefaultBackupPath()
        {
            return _backupFolder;
        }

        public async Task<string> CreateBackupAsync(string? destinationPath = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(_dbPath)) return string.Empty;

                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string fileName = $"Backup_{timestamp}.db";
                    string targetPath = destinationPath != null 
                        ? Path.Combine(destinationPath, fileName) 
                        : Path.Combine(_backupFolder, fileName);

                    File.Copy(_dbPath, targetPath, true);
                    CleanupOldBackups();
                    return targetPath;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Backup failed: {ex.Message}");
                    return string.Empty;
                }
            });
        }

        private void CleanupOldBackups()
        {
            try
            {
                var files = Directory.GetFiles(_backupFolder, "Backup_*.db");
                if (files.Length > 10)
                {
                    Array.Sort(files);
                    for (int i = 0; i < files.Length - 10; i++)
                    {
                        File.Delete(files[i]);
                    }
                }
            }
            catch { }
        }

        public async Task<bool> RestoreBackupAsync(string backupPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (File.Exists(backupPath))
                    {
                        File.Copy(backupPath, _dbPath, true);
                        return true;
                    }
                }
                catch { }
                return false;
            });
        }

        public void SetAutoBackup(bool enabled)
        {
            _autoBackupEnabled = enabled;
        }

        public bool IsAutoBackupEnabled()
        {
            return _autoBackupEnabled;
        }
    }
}
