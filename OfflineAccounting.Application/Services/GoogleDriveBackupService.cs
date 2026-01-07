using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using System.Security.Cryptography;
using System.Text;

namespace OfflineAccounting.Application.Services;

public interface IGoogleDriveBackupService
{
    Task<AuthResult> AuthenticateAsync();
    Task<UploadResult> UploadBackupAsync(string localFilePath, string password, IProgress<int>? progress = null);
    Task<List<DriveBackupInfo>> ListBackupsAsync();
    Task<DownloadResult> DownloadBackupAsync(string fileId, string localPath, IProgress<int>? progress = null);
    Task<bool> DeleteBackupAsync(string fileId);
    Task<StorageQuota> GetStorageQuotaAsync();
    Task RevokeAuthenticationAsync();
    bool IsAuthenticated { get; }
}

public record AuthResult(bool Success, string Message, string? UserEmail = null);
public record UploadResult(bool Success, string Message, string? FileId = null, long Size = 0);
public record DownloadResult(bool Success, string Message, long Size = 0);
public record StorageQuota(long UsedBytes, long TotalBytes, double UsedPercentage);
public record DriveBackupInfo(string FileId, string FileName, DateTime CreatedDate, long Size, string FormattedSize);

public class GoogleDriveBackupService : IGoogleDriveBackupService
{
    private const string ApplicationName = "Offline Accounting";
    private const string BackupFolderName = "OfflineAccounting";
    private const string BackupSubFolderName = "Backups";
    private static readonly string[] Scopes = { DriveService.Scope.DriveFile };

    private DriveService? _driveService;
    private UserCredential? _credential;
    private readonly IEncryptionService _encryptionService;
    private string? _backupFolderId;

    public bool IsAuthenticated => _driveService != null && _credential != null;

    public GoogleDriveBackupService(IEncryptionService encryptionService)
    {
        _encryptionService = encryptionService;
    }

    public async Task<AuthResult> AuthenticateAsync()
    {
        try
        {
            // Path to credentials.json (should be in app directory)
            string credPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "credentials.json");
            
            if (!File.Exists(credPath))
            {
                return new AuthResult(false, "credentials.json not found. Please download from Google Cloud Console.");
            }

            // Token storage path
            string tokenPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OfflineAccounting",
                "GoogleDriveToken");

            using var stream = new FileStream(credPath, FileMode.Open, FileAccess.Read);
            
            _credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets.FromStream(stream).Secrets,
                Scopes,
                "user",
                CancellationToken.None,
                new FileDataStore(tokenPath, true));

            // Create Drive API service
            _driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = _credential,
                ApplicationName = ApplicationName
            });

            // Ensure backup folder exists
            await EnsureBackupFolderExistsAsync();

            return new AuthResult(true, "Successfully connected to Google Drive", _credential.UserId);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, $"Authentication failed: {ex.Message}");
        }
    }

    public async Task<UploadResult> UploadBackupAsync(string localFilePath, string password, IProgress<int>? progress = null)
    {
        if (_driveService == null)
            return new UploadResult(false, "Not authenticated. Please connect to Google Drive first.");

        try
        {
            if (!File.Exists(localFilePath))
                return new UploadResult(false, "Local backup file not found");

            // Encrypt the file first
            string encryptedPath = localFilePath + ".enc";
            var encryptResult = await _encryptionService.EncryptFileAsync(localFilePath, encryptedPath, password);

            if (!encryptResult.Success)
                return new UploadResult(false, $"Encryption failed: {encryptResult.Message}");

            progress?.Report(30);

            // Prepare file metadata
            var fileMetadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = Path.GetFileName(encryptedPath),
                Parents = new List<string> { _backupFolderId! },
                Description = $"Encrypted backup created on {DateTime.Now:yyyy-MM-dd HH:mm:ss}"
            };

            // Upload file
            using var fileStream = new FileStream(encryptedPath, FileMode.Open, FileAccess.Read);
            var request = _driveService.Files.Create(fileMetadata, fileStream, "application/octet-stream");
            
            request.Fields = "id, name, size, createdTime";
            
            var uploadedFile = await request.UploadAsync();
            
            if (uploadedFile.Status != Google.Apis.Upload.UploadStatus.Completed)
            {
                File.Delete(encryptedPath);
                return new UploadResult(false, $"Upload failed: {uploadedFile.Exception?.Message}");
            }

            progress?.Report(100);

            var file = request.ResponseBody;
            
            // Clean up temporary encrypted file
            File.Delete(encryptedPath);

            return new UploadResult(true, "Backup uploaded successfully", file.Id, file.Size ?? 0);
        }
        catch (Exception ex)
        {
            return new UploadResult(false, $"Upload failed: {ex.Message}");
        }
    }

    public async Task<List<DriveBackupInfo>> ListBackupsAsync()
    {
        if (_driveService == null)
            return new List<DriveBackupInfo>();

        try
        {
            var request = _driveService.Files.List();
            request.Q = $"'{_backupFolderId}' in parents and trashed=false";
            request.Fields = "files(id, name, size, createdTime)";
            request.OrderBy = "createdTime desc";

            var result = await request.ExecuteAsync();
            
            return result.Files.Select(f => new DriveBackupInfo(
                f.Id,
                f.Name,
                f.CreatedTime ?? DateTime.Now,
                f.Size ?? 0,
                FormatFileSize(f.Size ?? 0)
            )).ToList();
        }
        catch
        {
            return new List<DriveBackupInfo>();
        }
    }

    public async Task<DownloadResult> DownloadBackupAsync(string fileId, string localPath, IProgress<int>? progress = null)
    {
        if (_driveService == null)
            return new DownloadResult(false, "Not authenticated");

        try
        {
            var request = _driveService.Files.Get(fileId);
            
            using var fileStream = new FileStream(localPath, FileMode.Create, FileAccess.Write);
            await request.DownloadAsync(fileStream);

            progress?.Report(100);

            var fileInfo = new FileInfo(localPath);
            return new DownloadResult(true, "Download completed successfully", fileInfo.Length);
        }
        catch (Exception ex)
        {
            return new DownloadResult(false, $"Download failed: {ex.Message}");
        }
    }

    public async Task<bool> DeleteBackupAsync(string fileId)
    {
        if (_driveService == null)
            return false;

        try
        {
            await _driveService.Files.Delete(fileId).ExecuteAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<StorageQuota> GetStorageQuotaAsync()
    {
        if (_driveService == null)
            return new StorageQuota(0, 0, 0);

        try
        {
            var request = _driveService.About.Get();
            request.Fields = "storageQuota";
            var about = await request.ExecuteAsync();

            long used = about.StorageQuota.Usage ?? 0;
            long total = about.StorageQuota.Limit ?? 0;
            double percentage = total > 0 ? (double)used / total * 100 : 0;

            return new StorageQuota(used, total, percentage);
        }
        catch
        {
            return new StorageQuota(0, 0, 0);
        }
    }

    public async Task RevokeAuthenticationAsync()
    {
        if (_credential != null)
        {
            await _credential.RevokeTokenAsync(CancellationToken.None);
        }

        _driveService?.Dispose();
        _driveService = null;
        _credential = null;
        _backupFolderId = null;
    }

    private async Task EnsureBackupFolderExistsAsync()
    {
        if (_driveService == null) return;

        // Check if main folder exists
        var mainFolderRequest = _driveService.Files.List();
        mainFolderRequest.Q = $"name='{BackupFolderName}' and mimeType='application/vnd.google-apps.folder' and trashed=false";
        mainFolderRequest.Fields = "files(id, name)";
        var mainFolderResult = await mainFolderRequest.ExecuteAsync();

        string mainFolderId;
        if (mainFolderResult.Files.Count == 0)
        {
            // Create main folder
            var folderMetadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = BackupFolderName,
                MimeType = "application/vnd.google-apps.folder"
            };
            var folder = await _driveService.Files.Create(folderMetadata).ExecuteAsync();
            mainFolderId = folder.Id;
        }
        else
        {
            mainFolderId = mainFolderResult.Files[0].Id;
        }

        // Check if backup subfolder exists
        var subFolderRequest = _driveService.Files.List();
        subFolderRequest.Q = $"name='{BackupSubFolderName}' and '{mainFolderId}' in parents and mimeType='application/vnd.google-apps.folder' and trashed=false";
        subFolderRequest.Fields = "files(id, name)";
        var subFolderResult = await subFolderRequest.ExecuteAsync();

        if (subFolderResult.Files.Count == 0)
        {
            // Create backup subfolder
            var folderMetadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = BackupSubFolderName,
                MimeType = "application/vnd.google-apps.folder",
                Parents = new List<string> { mainFolderId }
            };
            var folder = await _driveService.Files.Create(folderMetadata).ExecuteAsync();
            _backupFolderId = folder.Id;
        }
        else
        {
            _backupFolderId = subFolderResult.Files[0].Id;
        }
    }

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
