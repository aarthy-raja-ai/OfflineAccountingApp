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
    public partial class PurchaseHistoryViewModel : ObservableObject
    {
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Purchase> _purchases = new();

        [ObservableProperty]
        private ObservableCollection<Purchase> _filteredPurchases = new();

        [ObservableProperty]
        private ObservableCollection<Party> _vendors = new();

        [ObservableProperty]
        private Purchase? _selectedPurchase;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private DateTime? _fromDate;

        [ObservableProperty]
        private DateTime? _toDate;

        [ObservableProperty]
        private Party? _selectedVendorFilter;

        [ObservableProperty]
        private bool _isLoading;

        public PurchaseHistoryViewModel(
            IPurchaseRepository purchaseRepository,
            IPartyRepository partyRepository,
            IUserContext userContext)
        {
            _purchaseRepository = purchaseRepository;
            _partyRepository = partyRepository;
            _userContext = userContext;

            ToDate = DateTime.Today;
            FromDate = DateTime.Today.AddDays(-30);

            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            IsLoading = true;
            try
            {
                var vendors = await _partyRepository.GetAllAsync();
                Vendors = new ObservableCollection<Party>(vendors.Where(p => p.Type == Constants.PartyTypes.Vendor));

                var purchases = await _purchaseRepository.GetAllAsync();
                Purchases = new ObservableCollection<Purchase>(purchases.OrderByDescending(p => p.Date));
                
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                IsLoading = false;
            }
        }

        partial void OnSearchTextChanged(string value) => ApplyFilters();
        partial void OnFromDateChanged(DateTime? value) => ApplyFilters();
        partial void OnToDateChanged(DateTime? value) => ApplyFilters();
        partial void OnSelectedVendorFilterChanged(Party? value) => ApplyFilters();

        [RelayCommand]
        public void ApplyFilters()
        {
            var filtered = Purchases.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.ToLowerInvariant();
                filtered = filtered.Where(p =>
                    (p.PurchaseNumber?.ToLowerInvariant().Contains(search) ?? false) ||
                    (p.Party?.Name?.ToLowerInvariant().Contains(search) ?? false));
            }

            if (FromDate.HasValue)
                filtered = filtered.Where(p => p.Date >= FromDate.Value);
            
            if (ToDate.HasValue)
                filtered = filtered.Where(p => p.Date <= ToDate.Value.AddDays(1));

            if (SelectedVendorFilter != null)
                filtered = filtered.Where(p => p.PartyId == SelectedVendorFilter.Id);

            FilteredPurchases = new ObservableCollection<Purchase>(filtered);
        }

        [RelayCommand]
        public void RefreshAsync()
        {
            InitializeAsync();
        }

        [RelayCommand]
        public void DeletePurchase()
        {
            if (SelectedPurchase == null) return;
            // TODO: Implement delete logic if requested, for now just placeholder
            MessageBox.Show("Delete functionality for purchases can be implemented if needed.", "Info");
        }

        [RelayCommand]
        public async Task RecordPaymentAsync()
        {
            if (SelectedPurchase == null)
            {
                MessageBox.Show("Please select a purchase to record a payment.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (SelectedPurchase.BalanceAmount <= 0)
            {
                MessageBox.Show("This purchase is already fully paid.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Views.PaymentDialog(SelectedPurchase.BalanceAmount);
            dialog.ShowDialog();

            if (!dialog.IsSaved) return;

            decimal paymentAmount = dialog.PaymentAmount;

            if (paymentAmount <= 0)
            {
                MessageBox.Show("Please enter a valid positive amount.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (paymentAmount > SelectedPurchase.BalanceAmount)
            {
                MessageBox.Show($"Payment amount cannot exceed balance (₹{SelectedPurchase.BalanceAmount:N2}).", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SelectedPurchase.PaidAmount += paymentAmount;
                SelectedPurchase.BalanceAmount = SelectedPurchase.TotalAmount - SelectedPurchase.PaidAmount;
                await _purchaseRepository.UpdateAsync(SelectedPurchase);
                
                ApplyFilters();
                Views.ThemedMessageBox.ShowSuccess($"Payment of ₹{paymentAmount:N2} recorded on {dialog.PaymentDate:dd-MMM-yyyy} via {dialog.PaymentMode}.\nNew Balance: ₹{SelectedPurchase.BalanceAmount:N2}");
            }
            catch (Exception ex)
            {
                Views.ThemedMessageBox.ShowError($"Error recording payment: {ex.Message}");
            }

        }

    }
}

