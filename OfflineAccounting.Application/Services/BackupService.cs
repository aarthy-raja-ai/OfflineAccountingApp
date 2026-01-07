using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Services
{
    /// <summary>
    /// Local backup service for creating and restoring database backups
    /// </summary>
    public class BackupService
    {
        private readonly string _databasePath;
        private readonly string _backupDirectory;

        public BackupService(string databasePath)
        {
            _databasePath = databasePath;
            
            // Create backups folder in user's Documents
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            _backupDirectory = Path.Combine(documentsPath, "OfflineAccounting", "Backups");
            Directory.CreateDirectory(_backupDirectory);
        }

        /// <summary>
        /// Create a compressed backup of the database
        /// </summary>
        public async Task<BackupResult> CreateBackupAsync(string? customName = null)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var backupName = customName ?? $"Backup_{timestamp}";
                var backupFileName = $"{backupName}.zip";
                var backupPath = Path.Combine(_backupDirectory, backupFileName);

                // Check if database file exists
                if (!File.Exists(_databasePath))
                {
                    return new BackupResult
                    {
                        Success = false,
                        Message = "Database file not found",
                        BackupPath = null
                    };
                }

                // Create compressed backup
                await Task.Run(() =>
                {
                    using (var archive = ZipFile.Open(backupPath, ZipArchiveMode.Create))
                    {
                        archive.CreateEntryFromFile(_databasePath, Path.GetFileName(_databasePath));
                    }
                });

                var fileInfo = new FileInfo(backupPath);

                return new BackupResult
                {
                    Success = true,
                    Message = $"Backup created successfully ({FormatFileSize(fileInfo.Length)})",
                    BackupPath = backupPath,
                    BackupSize = fileInfo.Length,
                    BackupDate = DateTime.Now
                };
            }
            catch (Exception ex)
            {
                return new BackupResult
                {
                    Success = false,
                    Message = $"Backup failed: {ex.Message}",
                    BackupPath = null
                };
            }
        }

        /// <summary>
        /// Restore database from a backup file
        /// </summary>
        public async Task<BackupResult> RestoreBackupAsync(string backupPath)
        {
            try
            {
                if (!File.Exists(backupPath))
                {
                    return new BackupResult
                    {
                        Success = false,
                        Message = "Backup file not found"
                    };
                }

                // Create a temporary directory for extraction
                var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
                Directory.CreateDirectory(tempDir);

                try
                {
                    // Extract backup
                    await Task.Run(() =>
                    {
                        ZipFile.ExtractToDirectory(backupPath, tempDir);
                    });

                    // Find the database file in extracted contents
                    var extractedDbPath = Path.Combine(tempDir, Path.GetFileName(_databasePath));
                    
                    if (!File.Exists(extractedDbPath))
                    {
                        return new BackupResult
                        {
                            Success = false,
                            Message = "Database file not found in backup"
                        };
                    }

                    // Create a backup of current database before restoring
                    var currentBackupName = $"BeforeRestore_{DateTime.Now:yyyyMMdd_HHmmss}";
                    await CreateBackupAsync(currentBackupName);

                    // Replace current database with backup
                    File.Copy(extractedDbPath, _databasePath, overwrite: true);

                    return new BackupResult
                    {
                        Success = true,
                        Message = "Database restored successfully. Please restart the application.",
                        BackupPath = backupPath
                    };
                }
                finally
                {
                    // Clean up temp directory
                    if (Directory.Exists(tempDir))
                    {
                        Directory.Delete(tempDir, recursive: true);
                    }
                }
            }
            catch (Exception ex)
            {
                return new BackupResult
                {
                    Success = false,
                    Message = $"Restore failed: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Get list of available backups
        /// </summary>
        public List<BackupInfo> GetAvailableBackups()
        {
            try
            {
                var backups = new List<BackupInfo>();
                var backupFiles = Directory.GetFiles(_backupDirectory, "*.zip")
                    .OrderByDescending(f => File.GetCreationTime(f));

                foreach (var file in backupFiles)
                {
                    var fileInfo = new FileInfo(file);
                    backups.Add(new BackupInfo
                    {
                        FileName = Path.GetFileNameWithoutExtension(file),
                        FilePath = file,
                        Size = fileInfo.Length,
                        SizeFormatted = FormatFileSize(fileInfo.Length),
                        CreatedDate = fileInfo.CreationTime,
                        CreatedDateFormatted = fileInfo.CreationTime.ToString("dd-MM-yyyy HH:mm")
                    });
                }

                return backups;
            }
            catch
            {
                return new List<BackupInfo>();
            }
        }

        /// <summary>
        /// Delete old backups based on retention policy
        /// </summary>
        public int CleanupOldBackups(int retentionDays = 30)
        {
            try
            {
                var cutoffDate = DateTime.Now.AddDays(-retentionDays);
                var backupFiles = Directory.GetFiles(_backupDirectory, "*.zip");
                var deletedCount = 0;

                foreach (var file in backupFiles)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        File.Delete(file);
                        deletedCount++;
                    }
                }

                return deletedCount;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Delete a specific backup
        /// </summary>
        public bool DeleteBackup(string backupPath)
        {
            try
            {
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get backup directory path
        /// </summary>
        public string GetBackupDirectory()
        {
            return _backupDirectory;
        }

        /// <summary>
        /// Format file size to human-readable format
        /// </summary>
        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class BackupResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? BackupPath { get; set; }
        public long BackupSize { get; set; }
        public DateTime BackupDate { get; set; }
    }

    public class BackupInfo
    {
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public long Size { get; set; }
        public string SizeFormatted { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public string CreatedDateFormatted { get; set; } = string.Empty;
    }
}
