using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Security;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUserContext _userContext;
        private readonly IAccountingService _accountingService;
        private readonly Action _onLoginSuccess;

        [ObservableProperty]
        private Company _company;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private bool _isFirstRun;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isRegisterMode;

        [ObservableProperty]
        private string? _errorMessage;

        [ObservableProperty]
        private bool _showPassword;

        [ObservableProperty]
        private ObservableCollection<Company> _companies = new();

        [ObservableProperty]
        private Company? _selectedCompany;

        [ObservableProperty]
        private bool _showCompanySelection;

        public List<string> States => Domain.Constants.Constants.IndianStates;
        public List<string> GstTypes => Domain.Constants.Constants.GstTypes;

        [RelayCommand]
        private void SelectLogo()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|All Files (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                Company.LogoPath = openFileDialog.FileName;
                OnPropertyChanged(nameof(Company)); // Refresh UI
            }
        }

        public LoginViewModel(
            ICompanyRepository companyRepository, 
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IPasswordHasher passwordHasher,
            IUserContext userContext,
            IAccountingService accountingService,
            Action onLoginSuccess, 
            bool isFirstRun = false)
        {
            _companyRepository = companyRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _passwordHasher = passwordHasher;
            _userContext = userContext;
            _accountingService = accountingService;
            _onLoginSuccess = onLoginSuccess;
            
            IsFirstRun = isFirstRun;
            IsRegisterMode = isFirstRun;
            Company = new Company { FinancialYearStart = new DateTime(DateTime.Now.Year, 4, 1) };
        }

        [RelayCommand]
        private void ToggleMode()
        {
            IsRegisterMode = !IsRegisterMode;
            ErrorMessage = null;
        }

        [RelayCommand]
        private void SelectCompanyAndLogin()
        {
            if (SelectedCompany == null)
            {
                ErrorMessage = "Please select a company.";
                return;
            }

            _userContext.ActiveCompany = SelectedCompany;
            _onLoginSuccess?.Invoke();
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Username and Password are required.";
                return;
            }

            IsBusy = true;
            ErrorMessage = null;

            try
            {
                var user = await _userRepository.GetByUsernameAsync(Username);
                if (user == null || !_passwordHasher.VerifyPassword(Password, user.PasswordHash))
                {
                    ErrorMessage = "Invalid username or password.";
                    return;
                }

                _userContext.CurrentUser = user;
                
                // If user has only one company, select it automatically
                if (user.Companies.Count == 1)
                {
                    _userContext.ActiveCompany = user.Companies[0];
                    _onLoginSuccess?.Invoke();
                }
                else if (user.Companies.Count > 1)
                {
                    // Show company selection
                    Companies = new ObservableCollection<Company>(user.Companies);
                    SelectedCompany = Companies[0];
                    ShowCompanySelection = true;
                }
                else
                {
                    ErrorMessage = "No company assigned to this user.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Login failed: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task RegisterAdminAndCompanyAsync()
        {
            if (string.IsNullOrWhiteSpace(Company.Name) || string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Company Name, Username, and Password are required.";
                return;
            }

            IsBusy = true;
            ErrorMessage = null;

            try
            {
                // 1. Ensure Roles exist (Simple seed if missing)
                var adminRole = await _roleRepository.GetByNameAsync("Admin");
                if (adminRole == null)
                {
                    adminRole = new Role { Name = "Admin" };
                    await _roleRepository.AddAsync(adminRole);
                }

                // 2. Create Admin User
                var adminUser = new User
                {
                    Username = Username,
                    PasswordHash = _passwordHasher.HashPassword(Password),
                    FullName = "Administrator",
                    RoleId = adminRole.Id
                };
                await _userRepository.AddAsync(adminUser);

                // 3. Create Company
                Company.IsRegistered = true;
                await _companyRepository.AddAsync(Company);

                // 4. Link User to Company
                adminUser.Companies.Add(Company);
                await _userRepository.UpdateAsync(adminUser);

                // 5. Seed Default Ledgers
                await _accountingService.SeedDefaultLedgersAsync(Company.Id);

                // 6. Establish Session
                _userContext.CurrentUser = adminUser;
                _userContext.ActiveCompany = Company;

                _onLoginSuccess?.Invoke();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Registration failed: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
