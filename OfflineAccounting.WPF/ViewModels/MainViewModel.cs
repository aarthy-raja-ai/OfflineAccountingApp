using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using System;
using Microsoft.Extensions.DependencyInjection;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Infrastructure.Security;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Domain.Entities;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ICompanyRepository _companyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUserContext _userContext;
        private readonly IAccountingService _accountingService;
        private readonly IExpenseService _expenseService;

        [ObservableProperty]
        private object _currentView = null!;

        [ObservableProperty]
        private bool _isLoggedIn;

        [ObservableProperty]
        private bool _isAdmin;

        [ObservableProperty]
        private bool _isCashier;

        // UX Settings
        [ObservableProperty]
        private bool _isSidebarCollapsed;

        [ObservableProperty]
        private double _sidebarWidth = 260;

        [ObservableProperty]
        private bool _highContrastMode;

        [ObservableProperty]
        private double _fontScale = 1.0;

        // Computed property for collapsed sidebar width
        public double CollapsedWidth => 70;
        public double ExpandedWidth => 260;

        public MainViewModel(
            IServiceProvider serviceProvider, 
            ICompanyRepository companyRepository,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IPasswordHasher passwordHasher,
            IUserContext userContext,
            IAccountingService accountingService,
            IExpenseService expenseService)
        {
            _serviceProvider = serviceProvider;
            _companyRepository = companyRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _passwordHasher = passwordHasher;
            _userContext = userContext;
            _accountingService = accountingService;
            _expenseService = expenseService;
            
            CheckLoginStatus();
        }

        private async void CheckLoginStatus()
        {
            if (_userContext.IsLoggedIn && _userContext.HasActiveCompany)
            {
                IsLoggedIn = true;
                UpdateUserRoles();
                NavigateToDashboard();
            }
            else
            {
                IsLoggedIn = false;
                await NavigateToLogin();
            }
        }

        public async Task NavigateToLogin()
        {
            var companies = await _companyRepository.GetAllAsync();
            bool isFirstRun = !companies.Any();

            CurrentView = new LoginViewModel(
                _companyRepository, 
                _userRepository,
                _roleRepository,
                _passwordHasher,
                _userContext,
                _accountingService,
                () => 
                {
                    IsLoggedIn = true;
                    UpdateUserRoles();
                    NavigateToDashboard();
                }, isFirstRun);
        }

        private void UpdateUserRoles()
        {
            var role = _userContext.CurrentUser?.Role?.Name?.ToLower() ?? "user";
            IsAdmin = role == "admin";
            IsCashier = role == "cashier";
        }

        [RelayCommand]
        public void NavigateToDashboard()
        {
            if (_userContext.HasActiveCompany)
            {
                _ = _expenseService.ProcessRecurringExpensesAsync();
            }

            CurrentView = new DashboardViewModel(
                _serviceProvider.GetRequiredService<AppDbContext>(),
                _userContext,
                (viewName) => {
                    switch(viewName) {
                        case "Invoice": NavigateToInvoice(); break;
                        case "Purchase": NavigateToPurchase(); break;
                        case "Payment": NavigateToPayments(); break;
                        case "Party": NavigateToParties(); break;
                        case "Expense": NavigateToExpenses(); break;
                        case "StockAdjustment": NavigateToStockAdjustment(); break;
                        case "Quotation": NavigateToQuotation(); break;
                        case "Settings": NavigateToSettings(); break;
                        case "Items": NavigateToItems(); break;
                        case "InvoiceHistory": NavigateToInvoiceHistory(); break;
                        case "PurchaseHistory": NavigateToPurchaseHistory(); break;
                        case "Logout": _ = Logout(); break;
                    }
                });
        }

        [RelayCommand]
        public void NavigateToParties()
        {
             CurrentView = _serviceProvider.GetRequiredService<PartyViewModel>();
        }

        [RelayCommand]
        public void NavigateToItems()
        {
             CurrentView = _serviceProvider.GetRequiredService<ItemViewModel>();
        }

        [RelayCommand]
        public void NavigateToInvoice()
        {
             CurrentView = _serviceProvider.GetRequiredService<InvoiceViewModel>();
        }

        [RelayCommand]
        public void NavigateToPayments()
        {
             CurrentView = _serviceProvider.GetRequiredService<PaymentViewModel>();
        }

        [RelayCommand]
        public void NavigateToPurchase()
        {
            CurrentView = _serviceProvider.GetRequiredService<PurchaseViewModel>();
        }

        [RelayCommand]
        public void NavigateToPurchaseHistory()
        {
            CurrentView = _serviceProvider.GetRequiredService<PurchaseHistoryViewModel>();
        }

        [RelayCommand]
        public void NavigateToReports()
        {
             CurrentView = _serviceProvider.GetRequiredService<ReportViewModel>();
        }

        [RelayCommand]
        public void NavigateToSettings()
        {
             CurrentView = _serviceProvider.GetRequiredService<SettingsViewModel>();
        }

        [RelayCommand]
        public void NavigateToExpenses()
        {
             CurrentView = _serviceProvider.GetRequiredService<ExpenseViewModel>();
        }

        [RelayCommand]
        public void NavigateToStockAdjustment()
        {
             CurrentView = _serviceProvider.GetRequiredService<StockAdjustmentViewModel>();
        }

        [RelayCommand]
        public void NavigateToQuotation()
        {
             CurrentView = _serviceProvider.GetRequiredService<QuotationViewModel>();
        }

        [RelayCommand]
        public void NavigateToUserRoles()
        {
             CurrentView = _serviceProvider.GetRequiredService<UserRolesViewModel>();
        }

        [RelayCommand]
        public void NavigateToCreditNote()
        {
             CurrentView = _serviceProvider.GetRequiredService<CreditNoteViewModel>();
        }

        [RelayCommand]
        public void NavigateToInvoiceHistory()
        {
             var vm = _serviceProvider.GetRequiredService<InvoiceHistoryViewModel>();
             vm.OnEditRequested = (invoice) => EditInvoice(invoice);
             CurrentView = vm;
        }

        public void EditInvoice(Invoice invoice)
        {
            var vm = _serviceProvider.GetRequiredService<InvoiceViewModel>();
            _ = vm.LoadInvoiceForEdit(invoice.Id);
            CurrentView = vm;
        }

        [RelayCommand]
        public void NavigateToTransactionHistory()
        {
             CurrentView = _serviceProvider.GetRequiredService<TransactionHistoryViewModel>();
        }

        [RelayCommand]
        public void NavigateToDebitNote()
        {
             CurrentView = _serviceProvider.GetRequiredService<DebitNoteViewModel>();
        }

        [RelayCommand]
        public void NavigateToSalesReport()
        {
             CurrentView = _serviceProvider.GetRequiredService<SalesReportViewModel>();
        }

        [RelayCommand]
        public void NavigateToStaff()
        {
             CurrentView = _serviceProvider.GetRequiredService<StaffViewModel>();
        }

        [RelayCommand]
        public void NavigateToAttendance()
        {
             CurrentView = _serviceProvider.GetRequiredService<AttendanceViewModel>();
        }

        [RelayCommand]
        public void NavigateToRecurringExpenses()
        {
             CurrentView = _serviceProvider.GetRequiredService<RecurringExpenseViewModel>();
        }

        [RelayCommand]
        public void NavigateToJournalEntries()
        {
             CurrentView = _serviceProvider.GetRequiredService<JournalEntryViewModel>();
        }

        // UX Commands
        [RelayCommand]
        public void ToggleSidebar()
        {
            IsSidebarCollapsed = !IsSidebarCollapsed;
            SidebarWidth = IsSidebarCollapsed ? CollapsedWidth : ExpandedWidth;
        }

        [RelayCommand]
        public void ToggleHighContrast()
        {
            HighContrastMode = !HighContrastMode;
        }

        [RelayCommand]
        public void IncreaseFontSize()
        {
            if (FontScale < 1.5) FontScale += 0.1;
        }

        [RelayCommand]
        public void DecreaseFontSize()
        {
            if (FontScale > 0.8) FontScale -= 0.1;
        }

        [RelayCommand]
        public async Task Logout()
        {
            _userContext.CurrentUser = null;
            _userContext.ActiveCompany = null;
            IsLoggedIn = false;
            await NavigateToLogin();
        }

        [RelayCommand]
        public void ResetFontSize()
        {
            FontScale = 1.0;
        }
    }
}
