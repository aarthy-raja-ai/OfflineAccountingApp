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

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            IsLoading = true;
            try
            {
                var vendors = await _partyRepository.GetAllAsync();
                Vendors = new ObservableCollection<Party>(vendors.Where(p => p.Type == "Vendor"));

                var purchases = await _purchaseRepository.GetAllAsync();
                Purchases = new ObservableCollection<Purchase>(purchases.OrderByDescending(p => p.Date));
                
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
        public async Task RefreshAsync()
        {
            await InitializeAsync();
        }

        [RelayCommand]
        public void DeletePurchase()
        {
            if (SelectedPurchase == null) return;
            // TODO: Implement delete logic if requested, for now just placeholder
            MessageBox.Show("Delete functionality for purchases can be implemented if needed.", "Info");
        }
    }
}
