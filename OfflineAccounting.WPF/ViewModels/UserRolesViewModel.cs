using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class UserRolesViewModel : ObservableObject
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IUserContext _userContext;

        // Available modules for permissions
        public static readonly string[] Modules = { "Dashboard", "Invoice", "Payment", "Party", "Item", "Expense", "Purchase", "Report", "Settings" };

        [ObservableProperty]
        private ObservableCollection<Role> _roles = new();

        [ObservableProperty]
        private Role? _selectedRole;

        [ObservableProperty]
        private ObservableCollection<PermissionModel> _permissionMatrix = new();

        [ObservableProperty]
        private string _newRoleName = string.Empty;

        [ObservableProperty]
        private string _newRoleDescription = string.Empty;

        [ObservableProperty]
        private bool _isEditing = false;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public UserRolesViewModel(IRoleRepository roleRepository, IUserContext userContext)
        {
            _roleRepository = roleRepository;
            _userContext = userContext;
            _ = LoadRolesAsync();
        }

        private async Task LoadRolesAsync()
        {
            try
            {
                var roles = await _roleRepository.GetAllWithPermissionsAsync();
                Roles.Clear();
                foreach (var role in roles)
                {
                    Roles.Add(role);
                }

                if (Roles.Count > 0 && SelectedRole == null)
                {
                    SelectedRole = Roles.First();
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading roles: {ex.Message}";
            }
        }

        partial void OnSelectedRoleChanged(Role? value)
        {
            if (value != null)
            {
                LoadPermissionMatrix(value);
                IsEditing = !value.IsSystemRole;
            }
        }

        private void LoadPermissionMatrix(Role role)
        {
            PermissionMatrix.Clear();

            foreach (var module in Modules)
            {
                var existingPerm = role.Permissions.FirstOrDefault(p => p.Module == module);
                var permModel = new PermissionModel
                {
                    Module = module,
                    CanView = existingPerm?.CanView ?? false,
                    CanCreate = existingPerm?.CanCreate ?? false,
                    CanEdit = existingPerm?.CanEdit ?? false,
                    CanDelete = existingPerm?.CanDelete ?? false,
                    CanExport = existingPerm?.CanExport ?? false,
                    IsSystemRole = role.IsSystemRole
                };
                PermissionMatrix.Add(permModel);
            }
        }

        [RelayCommand]
        public async Task SavePermissionsAsync()
        {
            if (SelectedRole == null) return;

            try
            {
                // Update permissions
                foreach (var permModel in PermissionMatrix)
                {
                    var existingPerm = SelectedRole.Permissions.FirstOrDefault(p => p.Module == permModel.Module);
                    
                    if (existingPerm != null)
                    {
                        existingPerm.CanView = permModel.CanView;
                        existingPerm.CanCreate = permModel.CanCreate;
                        existingPerm.CanEdit = permModel.CanEdit;
                        existingPerm.CanDelete = permModel.CanDelete;
                        existingPerm.CanExport = permModel.CanExport;
                    }
                    else
                    {
                        SelectedRole.Permissions.Add(new Permission
                        {
                            RoleId = SelectedRole.Id,
                            Module = permModel.Module,
                            CanView = permModel.CanView,
                            CanCreate = permModel.CanCreate,
                            CanEdit = permModel.CanEdit,
                            CanDelete = permModel.CanDelete,
                            CanExport = permModel.CanExport
                        });
                    }
                }

                await _roleRepository.UpdateAsync(SelectedRole);
                StatusMessage = "Permissions saved successfully!";
                MessageBox.Show("Permissions saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error saving: {ex.Message}";
                MessageBox.Show($"Error saving permissions: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task CreateRoleAsync()
        {
            if (string.IsNullOrWhiteSpace(NewRoleName))
            {
                MessageBox.Show("Please enter a role name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var newRole = new Role
                {
                    Name = NewRoleName,
                    Description = NewRoleDescription,
                    IsSystemRole = false
                };

                await _roleRepository.AddAsync(newRole);

                // Create default permissions (all false)
                foreach (var module in Modules)
                {
                    newRole.Permissions.Add(new Permission
                    {
                        RoleId = newRole.Id,
                        Module = module,
                        CanView = false,
                        CanCreate = false,
                        CanEdit = false,
                        CanDelete = false,
                        CanExport = false
                    });
                }
                await _roleRepository.UpdateAsync(newRole);

                NewRoleName = string.Empty;
                NewRoleDescription = string.Empty;
                StatusMessage = "Role created successfully!";

                await LoadRolesAsync();
                SelectedRole = Roles.FirstOrDefault(r => r.Id == newRole.Id);

                MessageBox.Show("Role created successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                MessageBox.Show($"Error creating role: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteRoleAsync()
        {
            if (SelectedRole == null) return;

            if (SelectedRole.IsSystemRole)
            {
                MessageBox.Show("System roles cannot be deleted.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Are you sure you want to delete the role '{SelectedRole.Name}'?", 
                "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _roleRepository.DeleteAsync(SelectedRole.Id);
                    StatusMessage = "Role deleted successfully!";
                    await LoadRolesAsync();
                }
                catch (Exception ex)
                {
                    StatusMessage = $"Error: {ex.Message}";
                    MessageBox.Show($"Error deleting role: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        public void ResetPermissions()
        {
            if (SelectedRole != null)
            {
                LoadPermissionMatrix(SelectedRole);
                StatusMessage = "Permissions reset to last saved state.";
            }
        }
    }

    /// <summary>
    /// Helper class for permission matrix binding
    /// </summary>
    public partial class PermissionModel : ObservableObject
    {
        [ObservableProperty]
        private string _module = string.Empty;

        [ObservableProperty]
        private bool _canView;

        [ObservableProperty]
        private bool _canCreate;

        [ObservableProperty]
        private bool _canEdit;

        [ObservableProperty]
        private bool _canDelete;

        [ObservableProperty]
        private bool _canExport;

        [ObservableProperty]
        private bool _isSystemRole;
    }
}
