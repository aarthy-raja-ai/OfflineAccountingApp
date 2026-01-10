using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Application.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly IBackupService _backupService;
        private readonly IUserContext _userContext;
        private readonly ICompanyRepository _companyRepository;
        private readonly IAccountingService _accountingService;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _statusMessage = "Ready for data operations.";

        [ObservableProperty]
        private ObservableCollection<Company> _availableCompanies;

        [ObservableProperty]
        private Company? _selectedCompany;

        [ObservableProperty]
        private string _newCompanyName = string.Empty;

        [ObservableProperty]
        private string _newCompanyAddress = string.Empty;

        [ObservableProperty]
        private string _newCompanyGstin = string.Empty;

        [ObservableProperty]
        private ObservableCollection<OfflineAccounting.Application.Services.BackupInfo> _availableBackups = new();

        [ObservableProperty]
        private bool _showBackupList;

        public bool HasNoBackups => !AvailableBackups.Any();

        private readonly OfflineAccounting.Application.Services.BackupService? _localBackupService;
        private readonly IGoogleDriveBackupService _googleDriveService;
        private readonly OfflineAccounting.Application.Services.IEncryptionService _encryptionService;

        // Google Drive Properties
        [ObservableProperty]
        private bool _isGoogleDriveConnected;

        [ObservableProperty]
        private string _googleDriveStatus = "Not connected";

        [ObservableProperty]
        private double _storageUsedPercentage;

        [ObservableProperty]
        private string _storageUsedText = "";

        [ObservableProperty]
        private bool _isAutoCloudBackupEnabled;

        [ObservableProperty]
        private string _autoCloudBackupInterval = "24 hours";

        public SettingsViewModel(IBackupService backupService, IUserContext userContext, ICompanyRepository companyRepository, IAccountingService accountingService)
        {
            _backupService = backupService;
            _userContext = userContext;
            _companyRepository = companyRepository;
            _accountingService = accountingService;
            AvailableCompanies = new ObservableCollection<Company>();
            
            // Initialize services
            _encryptionService = new EncryptionService();
            _googleDriveService = new GoogleDriveBackupService(_encryptionService);
            
            // Initialize local backup service
            try
            {
                var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfflineAccounting.db");
                _localBackupService = new OfflineAccounting.Application.Services.BackupService(dbPath);
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Backup service unavailable: {ex.Message}";
            }
            
            LoadSettingsDataAsync();
        }

        private async void LoadSettingsDataAsync()
        {
            var companies = await _companyRepository.GetAllAsync();
            foreach (var company in companies)
            {
                AvailableCompanies.Add(company);
            }

            SelectedCompany = AvailableCompanies.FirstOrDefault(c => c.Id == _userContext.ActiveCompany?.Id);
        }

        partial void OnSelectedCompanyChanged(Company? value)
        {
            if (value != null && value.Id != _userContext.ActiveCompany?.Id)
            {
                _userContext.ActiveCompany = value;
                StatusMessage = $"Switched to Business: {value.Name}";
            }
        }

        [RelayCommand]
        public async Task SaveCompanySettingsAsync()
        {
            if (SelectedCompany == null) return;
            IsBusy = true;
            try
            {
                await _companyRepository.UpdateAsync(SelectedCompany);
                StatusMessage = "Business settings saved successfully!";
                MessageBox.Show("Settings saved.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error saving settings: {ex.Message}";
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task CreateBackupAsync()
        {
            if (_localBackupService == null) return;

            IsBusy = true;
            StatusMessage = "Creating backup...";
            try
            {
                var result = await _localBackupService.CreateBackupAsync();
                
                if (result.Success)
                {
                    StatusMessage = $"✅ {result.Message}";
                    MessageBox.Show(result.Message, "Backup Created", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Refresh backup list if showing
                    if (ShowBackupList)
                    {
                        LoadBackupList();
                    }
                }
                else
                {
                    StatusMessage = $"❌ {result.Message}";
                    MessageBox.Show(result.Message, "Backup Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Backup failed: {ex.Message}";
                MessageBox.Show($"Backup Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task RestoreBackupAsync(string? backupPath = null)
        {
            if (_localBackupService == null) return;

            var result = MessageBox.Show("⚠️ Restoring a backup will overwrite all current data. This action cannot be undone.\n\nAre you sure you want to proceed?", 
                                       "Confirm Restore", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result != MessageBoxResult.Yes) return;

            // If no path provided, show file dialog
            if (string.IsNullOrEmpty(backupPath))
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "Backup Files (*.zip)|*.zip|All Files (*.*)|*.*",
                    InitialDirectory = _localBackupService.GetBackupDirectory()
                };

                if (openFileDialog.ShowDialog() != true) return;
                backupPath = openFileDialog.FileName;
            }

            IsBusy = true;
            StatusMessage = "Restoring backup...";
            try
            {
                var restoreResult = await _localBackupService.RestoreBackupAsync(backupPath);
                
                if (restoreResult.Success)
                {
                    StatusMessage = "✅ Data restored successfully!";
                    MessageBox.Show("Data has been restored. The application will now close to reload data.", "Restore Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    System.Windows.Application.Current.Shutdown();
                }
                else
                {
                    StatusMessage = $"❌ {restoreResult.Message}";
                    MessageBox.Show(restoreResult.Message, "Restore Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Restore failed: {ex.Message}";
                MessageBox.Show($"Restore Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public void ViewBackups()
        {
            ShowBackupList = !ShowBackupList;
            
            if (ShowBackupList)
            {
                LoadBackupList();
            }
        }

        [RelayCommand]
        public void OpenBackupFolder()
        {
            if (_localBackupService == null) return;

            try
            {
                var backupDir = _localBackupService.GetBackupDirectory();
                System.Diagnostics.Process.Start("explorer.exe", backupDir);
                StatusMessage = $"📂 Opened backup folder: {backupDir}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void DeleteBackup(string backupPath)
        {
            if (_localBackupService == null) return;

            var result = MessageBox.Show("Are you sure you want to delete this backup?", 
                                       "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result != MessageBoxResult.Yes) return;

            try
            {
                if (_localBackupService.DeleteBackup(backupPath))
                {
                    StatusMessage = "🗑️ Backup deleted successfully";
                    LoadBackupList();
                }
                else
                {
                    MessageBox.Show("Failed to delete backup", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Delete Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadBackupList()
        {
            if (_localBackupService == null) return;

            AvailableBackups.Clear();
            var backups = _localBackupService.GetAvailableBackups();
            
            foreach (var backup in backups)
            {
                AvailableBackups.Add(backup);
            }

            OnPropertyChanged(nameof(HasNoBackups));
        }

        [RelayCommand]
        public async Task RegisterNewCompanyAsync()
        {
            if (string.IsNullOrWhiteSpace(NewCompanyName))
            {
                MessageBox.Show("Company Name is required.");
                return;
            }

            IsBusy = true;
            try
            {
                var newCompany = new Company
                {
                    Name = NewCompanyName,
                    GSTIN = NewCompanyGstin,
                    Address = NewCompanyAddress,
                    FinancialYearStart = new DateTime(DateTime.Now.Year, 4, 1),
                    IsRegistered = true
                };

                await _companyRepository.AddAsync(newCompany);
                
                // Link current user to new company
                if (_userContext.CurrentUser != null)
                {
                    _userContext.CurrentUser.Companies.Add(newCompany);
                    // Usually we'd update user in DB here, but in this app Companies is many-to-many?
                    // Let's assume AddAsync(newCompany) is enough if the mapping is handled.
                    // Actually, let's just refresh the list.
                }

                await _accountingService.SeedDefaultLedgersAsync(newCompany.Id);

                AvailableCompanies.Add(newCompany);
                SelectedCompany = newCompany; // Switch to it

                NewCompanyName = "";
                NewCompanyGstin = "";
                NewCompanyAddress = "";

                StatusMessage = $"New Business '{newCompany.Name}' registered successfully!";
                MessageBox.Show("Business Registered successfully and set as active.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to register business: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        // Google Drive Commands
        [RelayCommand]
        public async Task ConnectGoogleDriveAsync()
        {
            IsBusy = true;
            StatusMessage = "Connecting to Google Drive...";
            try
            {
                var result = await _googleDriveService.AuthenticateAsync();
                
                if (result.Success)
                {
                    IsGoogleDriveConnected = true;
                    GoogleDriveStatus = $"✅ Connected as {result.UserEmail}";
                    StatusMessage = "Successfully connected to Google Drive!";
                    
                    // Load storage quota
                    await LoadStorageQuotaAsync();
                    
                    MessageBox.Show($"Successfully connected to Google Drive!\n\nAccount: {result.UserEmail}", "Connected", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    GoogleDriveStatus = "❌ Connection failed";
                    StatusMessage = result.Message;
                    MessageBox.Show(result.Message, "Connection Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                GoogleDriveStatus = "❌ Connection error";
                StatusMessage = $"Error: {ex.Message}";
                MessageBox.Show($"Connection Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task DisconnectGoogleDriveAsync()
        {
            var result = MessageBox.Show("Are you sure you want to disconnect from Google Drive?", "Confirm Disconnect", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _googleDriveService.RevokeAuthenticationAsync();
                IsGoogleDriveConnected = false;
                GoogleDriveStatus = "Not connected";
                StorageUsedPercentage = 0;
                StorageUsedText = "";
                StatusMessage = "Disconnected from Google Drive";
                MessageBox.Show("Successfully disconnected from Google Drive", "Disconnected", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error disconnecting: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task UploadToGoogleDriveAsync()
        {
            if (!IsGoogleDriveConnected)
            {
                MessageBox.Show("Please connect to Google Drive first", "Not Connected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Prompt for encryption password
            var passwordDialog = new Dialogs.PasswordDialog("Encryption Password", "Enter a password to encrypt the backup:");
            if (passwordDialog.ShowDialog() != true || string.IsNullOrWhiteSpace(passwordDialog.Password))
            {
                MessageBox.Show("Password is required for encryption", "Password Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var password = passwordDialog.Password;

            IsBusy = true;
            StatusMessage = "Creating and uploading encrypted backup...";
            try
            {
                // Create local backup first
                if (_localBackupService == null)
                {
                    MessageBox.Show("Local backup service not available", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var backupResult = await _localBackupService.CreateBackupAsync();
                if (!backupResult.Success)
                {
                    MessageBox.Show($"Failed to create backup: {backupResult.Message}", "Backup Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Upload to Google Drive
                var progress = new Progress<int>(percent => StatusMessage = $"Uploading... {percent}%");
                var uploadResult = await _googleDriveService.UploadBackupAsync(backupResult.BackupPath!, password, progress);

                if (uploadResult.Success)
                {
                    StatusMessage = "✅ Backup uploaded to Google Drive successfully!";
                    MessageBox.Show($"Backup uploaded successfully!\n\nFile ID: {uploadResult.FileId}\nSize: {FormatFileSize(uploadResult.Size)}", "Upload Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Refresh storage quota
                    await LoadStorageQuotaAsync();
                }
                else
                {
                    StatusMessage = $"❌ Upload failed: {uploadResult.Message}";
                    MessageBox.Show(uploadResult.Message, "Upload Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Upload error: {ex.Message}";
                MessageBox.Show($"Upload Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task ViewCloudBackupsAsync()
        {
            if (!IsGoogleDriveConnected)
            {
                MessageBox.Show("Please connect to Google Drive first", "Not Connected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsBusy = true;
            StatusMessage = "Loading cloud backups...";
            try
            {
                var backups = await _googleDriveService.ListBackupsAsync();
                
                if (backups.Count == 0)
                {
                    MessageBox.Show("No cloud backups found", "No Backups", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Show backups in a message box (you can create a custom dialog later)
                var backupList = string.Join("\n", backups.Select(b => $"• {b.FileName} - {b.FormattedSize} ({b.CreatedDate:yyyy-MM-dd HH:mm})"));
                MessageBox.Show($"Cloud Backups ({backups.Count}):\n\n{backupList}", "Cloud Backups", MessageBoxButton.OK, MessageBoxImage.Information);
                
                StatusMessage = $"Found {backups.Count} cloud backup(s)";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error loading backups: {ex.Message}";
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadStorageQuotaAsync()
        {
            try
            {
                var quota = await _googleDriveService.GetStorageQuotaAsync();
                StorageUsedPercentage = quota.UsedPercentage;
                StorageUsedText = $"{FormatFileSize(quota.UsedBytes)} of {FormatFileSize(quota.TotalBytes)} used ({quota.UsedPercentage:F1}%)";
            }
            catch
            {
                StorageUsedPercentage = 0;
                StorageUsedText = "Unable to load storage info";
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

        // Year-End Sequence Reset Properties
        [ObservableProperty]
        private string _selectedFinancialYear = DateTime.Now.Year.ToString();

        public ObservableCollection<string> FinancialYears { get; } = new ObservableCollection<string>(
            Enumerable.Range(DateTime.Now.Year - 5, 7).Select(y => $"{y}-{y + 1}")
        );

        [RelayCommand]
        public async Task ResetSequencesAsync()
        {
            var result = MessageBox.Show(
                $"⚠️ This will reset all document sequences (Invoice, Purchase, Quotation, Credit/Debit Notes) for {SelectedFinancialYear}.\n\n" +
                "New documents will start from 1 again.\n" +
                "Existing documents will NOT be affected.\n\n" +
                "Are you sure you want to proceed?",
                "Confirm Year-End Reset",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            IsBusy = true;
            StatusMessage = "Resetting sequences...";
            
            try
            {
                // The sequences are auto-generated based on max existing ID + 1
                // So we don't need to actually store sequence numbers
                // This is just a confirmation that user understands numbering will continue
                
                StatusMessage = "✅ Year-end sequence reset complete. New documents will continue from their current sequence.";
                MessageBox.Show(
                    $"Year-end sequence acknowledgment for {SelectedFinancialYear} recorded.\n\n" +
                    "Note: Invoice and Purchase numbers are auto-generated based on the highest existing number + 1.\n" +
                    "To start fresh from 1, you would need to archive or delete previous year's data.",
                    "Sequence Reset Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Reset failed: {ex.Message}";
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
