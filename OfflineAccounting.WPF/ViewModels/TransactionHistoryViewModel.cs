using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class TransactionHistoryViewModel : ObservableObject
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Payment> _payments = new();

        [ObservableProperty]
        private ObservableCollection<Payment> _filteredPayments = new();

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private Payment? _selectedPayment;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private DateTime? _fromDate;

        [ObservableProperty]
        private DateTime? _toDate;

        [ObservableProperty]
        private Party? _selectedPartyFilter;

        [ObservableProperty]
        private string _selectedTypeFilter = "All";

        [ObservableProperty]
        private string _selectedModeFilter = "All";

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private decimal _totalReceipts;

        [ObservableProperty]
        private decimal _totalPayments;

        public ObservableCollection<string> TypeFilters { get; } = new(new[] { "All" }.Concat(Constants.PaymentTypes.All));

        public ObservableCollection<string> ModeFilters { get; } = new(new[] { "All" }.Concat(Constants.PaymentModes.All));

        public TransactionHistoryViewModel(
            IPaymentRepository paymentRepository,
            IPartyRepository partyRepository,
            IUserContext userContext)
        {
            _paymentRepository = paymentRepository;
            _partyRepository = partyRepository;
            _userContext = userContext;

            // Set default date range (last 30 days)
            ToDate = DateTime.Today;
            FromDate = DateTime.Today.AddDays(-30);

            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            try
            {
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading transaction history: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                var parties = await _partyRepository.GetAllAsync();
                Parties = new ObservableCollection<Party>(parties);

                var payments = await _paymentRepository.GetAllAsync();
                Payments = new ObservableCollection<Payment>(payments.OrderByDescending(p => p.Date));
                
                ApplyFilters();
            }
            finally
            {
                IsLoading = false;
            }
        }

        partial void OnSearchTextChanged(string value) => ApplyFilters();
        partial void OnFromDateChanged(DateTime? value) => ApplyFilters();
        partial void OnToDateChanged(DateTime? value) => ApplyFilters();
        partial void OnSelectedPartyFilterChanged(Party? value) => ApplyFilters();
        partial void OnSelectedTypeFilterChanged(string value) => ApplyFilters();
        partial void OnSelectedModeFilterChanged(string value) => ApplyFilters();

        [RelayCommand]
        public void ApplyFilters()
        {
            var filtered = Payments.AsEnumerable();

            // Text search (remarks, party name)
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.ToLowerInvariant();
                filtered = filtered.Where(p =>
                    (p.Remarks?.ToLowerInvariant().Contains(search) ?? false) ||
                    (p.Party?.Name?.ToLowerInvariant().Contains(search) ?? false) ||
                    (p.Mode?.ToLowerInvariant().Contains(search) ?? false));
            }

            // Date range filter
            if (FromDate.HasValue)
            {
                filtered = filtered.Where(p => p.Date >= FromDate.Value);
            }
            if (ToDate.HasValue)
            {
                filtered = filtered.Where(p => p.Date <= ToDate.Value.AddDays(1));
            }

            // Party filter
            if (SelectedPartyFilter != null)
            {
                filtered = filtered.Where(p => p.PartyId == SelectedPartyFilter.Id);
            }

            // Type filter (Receipt/Payment)
            if (SelectedTypeFilter != "All")
            {
                filtered = filtered.Where(p => p.Type == SelectedTypeFilter);
            }

            // Mode filter (Cash/Bank/etc.)
            if (SelectedModeFilter != "All")
            {
                filtered = filtered.Where(p => p.Mode == SelectedModeFilter);
            }

            var filteredList = filtered.ToList();
            FilteredPayments = new ObservableCollection<Payment>(filteredList);

            // Calculate totals
            TotalReceipts = filteredList.Where(p => p.Type == Constants.PaymentTypes.Receipt).Sum(p => p.Amount);
            TotalPayments = filteredList.Where(p => p.Type == Constants.PaymentTypes.Payment).Sum(p => p.Amount);
        }

        [RelayCommand]
        public void ClearFilters()
        {
            SearchText = string.Empty;
            FromDate = DateTime.Today.AddDays(-30);
            ToDate = DateTime.Today;
            SelectedPartyFilter = null;
            SelectedTypeFilter = "All";
            SelectedModeFilter = "All";
            ApplyFilters();
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            await LoadDataAsync();
        }

        [RelayCommand]
        public async Task DeleteTransactionAsync()
        {
            if (SelectedPayment == null)
            {
                MessageBox.Show("Please select a transaction to delete.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete this {SelectedPayment.Type} of ₹{SelectedPayment.Amount:N2}?\n\nThis action cannot be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _paymentRepository.DeleteAsync(SelectedPayment.Id);
                Payments.Remove(SelectedPayment);
                ApplyFilters();
                MessageBox.Show("Transaction deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting transaction: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
