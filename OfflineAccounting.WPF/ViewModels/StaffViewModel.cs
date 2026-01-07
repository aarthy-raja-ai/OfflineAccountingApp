using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class StaffViewModel : ObservableObject
    {
        private readonly AppDbContext _context;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;
        private readonly IEncryptionService _encryptionService;

        [ObservableProperty]
        private ObservableCollection<Staff> _staffList = new();

        [ObservableProperty]
        private Staff _currentStaff = null!;

        [ObservableProperty]
        private Staff? _selectedStaff;

        [ObservableProperty]
        private bool _isEditing;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private bool _hasPhoto;

        [ObservableProperty]
        private ObservableCollection<string> _documents = new(); // Shows filenames
        
        private System.Collections.Generic.List<string> _fullDocPaths = new(); // Stores actual encrypted paths

        public int DocumentCount => Documents.Count;

        // Role options
        public ObservableCollection<string> RoleOptions { get; } = new()
        {
            "Admin", "Manager", "Accountant", "Sales Executive", "Cashier", "Warehouse", "Delivery", "Other"
        };

        public StaffViewModel(AppDbContext context, IUserContext userContext, IAuditService auditService, IEncryptionService encryptionService)
        {
            _context = context;
            _userContext = userContext;
            _auditService = auditService;
            _encryptionService = encryptionService;
            CreateNewStaff();
            _ = LoadStaffAsync();
        }

        private void CreateNewStaff()
        {
            CurrentStaff = new Staff
            {
                JoiningDate = DateTime.Today,
                IsActive = true
            };
            Documents.Clear();
            _fullDocPaths.Clear();
            HasPhoto = false;
            IsEditing = false;
            OnPropertyChanged(nameof(DocumentCount));
        }

        [RelayCommand]
        public void UploadPhoto()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
                Title = "Select Profile Photo"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // Create staff photos folder
                    var photoDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StaffPhotos");
                    if (!Directory.Exists(photoDir)) Directory.CreateDirectory(photoDir);

                    // Copy file with unique name
                    var ext = Path.GetExtension(dialog.FileName);
                    var newFileName = $"staff_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var destPath = Path.Combine(photoDir, newFileName);
                    File.Copy(dialog.FileName, destPath, true);

                    CurrentStaff.PhotoPath = destPath;
                    HasPhoto = true;
                    OnPropertyChanged(nameof(CurrentStaff));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uploading photo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        public void RemovePhoto()
        {
            CurrentStaff.PhotoPath = null;
            HasPhoto = false;
            OnPropertyChanged(nameof(CurrentStaff));
        }

        [RelayCommand]
        public async Task UploadDocument()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Documents|*.pdf;*.doc;*.docx;*.jpg;*.png|All Files|*.*",
                Title = "Select Document",
                Multiselect = true
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var docDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StaffDocuments");
                    if (!Directory.Exists(docDir)) Directory.CreateDirectory(docDir);

                    foreach (var file in dialog.FileNames)
                    {
                        var fileName = Path.GetFileName(file);
                        var encryptedFileName = $"{DateTime.Now:yyyyMMddHHmmss}_{fileName}.enc";
                        var destPath = Path.Combine(docDir, encryptedFileName);

                        // Encrypt and save
                        await _encryptionService.EncryptFileAsync(file, destPath);
                        
                        _fullDocPaths.Add(destPath);
                        Documents.Add(fileName);
                    }
                    OnPropertyChanged(nameof(DocumentCount));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uploading document: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        public void RemoveDocument(string docName)
        {
            int index = Documents.IndexOf(docName);
            if (index >= 0)
            {
                Documents.RemoveAt(index);
                if (index < _fullDocPaths.Count)
                    _fullDocPaths.RemoveAt(index);
            }
            OnPropertyChanged(nameof(DocumentCount));
        }

        [RelayCommand]
        public async Task ViewDocument(string docName)
        {
            int index = Documents.IndexOf(docName);
            if (index < 0 || index >= _fullDocPaths.Count) return;

            string encryptedPath = _fullDocPaths[index];
            if (!File.Exists(encryptedPath))
            {
                MessageBox.Show("Encrypted file not found.", "Error");
                return;
            }

            try
            {
                // Decrypt to temp file
                string tempPath = Path.Combine(Path.GetTempPath(), docName);
                await _encryptionService.DecryptFileAsync(encryptedPath, tempPath);

                // Open with default app
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tempPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening document: {ex.Message}", "Error");
            }
        }

        [RelayCommand]
        public async Task LoadStaffAsync()
        {
            if (_userContext.ActiveCompany == null) return;

            var staff = await _context.Staff
                .IgnoreQueryFilters()
                .Where(s => s.CompanyId == _userContext.ActiveCompany.Id)
                .OrderBy(s => s.Name)
                .ToListAsync();

            StaffList = new ObservableCollection<Staff>(staff);
        }

        [RelayCommand]
        public async Task SaveStaffAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentStaff.Name))
            {
                MessageBox.Show("Please enter staff name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                CurrentStaff.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentStaff.DocumentPaths = string.Join(",", _fullDocPaths);
                
                bool isNew = CurrentStaff.Id == 0;

                if (isNew)
                {
                    _context.Staff.Add(CurrentStaff);
                }
                else
                {
                    _context.Staff.Update(CurrentStaff);
                }

                await _context.SaveChangesAsync();
                
                // Audit log
                await _auditService.LogActionAsync(
                    isNew ? "Create" : "Update",
                    "Staff",
                    CurrentStaff.Id.ToString(),
                    $"{(isNew ? "Created" : "Updated")} staff: {CurrentStaff.Name}, Role: {CurrentStaff.Role}"
                );

                MessageBox.Show("Staff saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                CreateNewStaff();
                await LoadStaffAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving staff: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void EditStaff(Staff staff)
        {
            if (staff == null) return;
            
            CurrentStaff = new Staff
            {
                Id = staff.Id,
                Name = staff.Name,
                Phone = staff.Phone,
                Email = staff.Email,
                Address = staff.Address,
                Role = staff.Role,
                JoiningDate = staff.JoiningDate,
                Salary = staff.Salary,
                PhotoPath = staff.PhotoPath,
                IsActive = staff.IsActive,
                CompanyId = staff.CompanyId
            };
            HasPhoto = !string.IsNullOrEmpty(staff.PhotoPath);
            
            Documents.Clear();
            _fullDocPaths.Clear();
            if (!string.IsNullOrEmpty(staff.DocumentPaths))
            {
                foreach (var path in staff.DocumentPaths.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    _fullDocPaths.Add(path);
                    Documents.Add(Path.GetFileName(path).Replace(".enc", ""));
                }
            }
            OnPropertyChanged(nameof(DocumentCount));
            IsEditing = true;
        }

        [RelayCommand]
        public async Task DeleteStaffAsync(Staff staff)
        {
            if (staff == null) return;

            var result = MessageBox.Show($"Delete {staff.Name}?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                var staffName = staff.Name;
                var staffId = staff.Id.ToString();
                
                _context.Staff.Remove(staff);
                await _context.SaveChangesAsync();

                // Audit log
                await _auditService.LogActionAsync(
                    "Delete",
                    "Staff",
                    staffId,
                    $"Deleted staff: {staffName}"
                );

                await LoadStaffAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting staff: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void NewStaff()
        {
            CreateNewStaff();
        }

        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _ = LoadStaffAsync();
                return;
            }

            var search = value.ToLowerInvariant();
            var filtered = StaffList.Where(s =>
                (s.Name?.ToLowerInvariant().Contains(search) ?? false) ||
                (s.Phone?.ToLowerInvariant().Contains(search) ?? false) ||
                (s.Role?.ToLowerInvariant().Contains(search) ?? false));

            StaffList = new ObservableCollection<Staff>(filtered);
        }
    }
}
