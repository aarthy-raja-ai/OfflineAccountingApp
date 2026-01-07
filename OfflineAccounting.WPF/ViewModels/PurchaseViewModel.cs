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
    public partial class PurchaseViewModel : ObservableObject
    {
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IItemRepository _itemRepository;
        private readonly IGstService _gstService;
        private readonly IAccountingService _accountingService;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private Purchase _currentPurchase = null!;

        [ObservableProperty]
        private ObservableCollection<Party> _vendors = new();

        [ObservableProperty]
        private Party? _selectedVendor;

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private Item? _selectedItem;

        [ObservableProperty]
        private decimal _currentQty = 1;

        [ObservableProperty]
        private decimal _currentRate;

        // Product search properties
        [ObservableProperty]
        private string _productSearchText = string.Empty;

        [ObservableProperty]
        private bool _showProductSuggestions;

        [ObservableProperty]
        private ObservableCollection<Item> _filteredItems = new();

        partial void OnProductSearchTextChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length < 1)
            {
                ShowProductSuggestions = false;
                FilteredItems.Clear();
                return;
            }

            var searchLower = value.ToLowerInvariant();
            var matches = Items?.Where(i =>
                (i.Name?.ToLowerInvariant().Contains(searchLower) ?? false) ||
                (i.Barcode?.ToLowerInvariant().Contains(searchLower) ?? false) ||
                (i.HSNCode?.ToLowerInvariant().Contains(searchLower) ?? false)
            ).Take(10).ToList() ?? new List<Item>();

            FilteredItems = new ObservableCollection<Item>(matches);
            ShowProductSuggestions = matches.Any();
        }

        partial void OnSelectedItemChanged(Item? value)
        {
            if (value != null)
            {
                ProductSearchText = value.Name;
                CurrentRate = value.PurchasePrice;
                ShowProductSuggestions = false;
            }
        }

        public PurchaseViewModel(
            IPurchaseRepository purchaseRepository,
            IPartyRepository partyRepository,
            IItemRepository itemRepository,
            IGstService gstService,
            IAccountingService accountingService,
            IUserContext userContext)
        {
            _purchaseRepository = purchaseRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _gstService = gstService;
            _accountingService = accountingService;
            _userContext = userContext;

            InitializePurchase();
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await LoadMasterDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void InitializePurchase()
        {
            CurrentPurchase = new Purchase
            {
                Date = DateTime.Now,
                PurchaseNumber = "PUR-TEMP",
                Items = new List<PurchaseItem>()
            };
            SelectedItem = null;
            ProductSearchText = string.Empty;
        }

        private async Task LoadMasterDataAsync()
        {
            var parties = await _partyRepository.GetAllAsync();
            Vendors = new ObservableCollection<Party>(parties.Where(p => p.Type == "Vendor"));
            
            var items = await _itemRepository.GetAllAsync();
            Items = new ObservableCollection<Item>(items);
        }

        [RelayCommand]
        public void AddItem()
        {
            if (SelectedItem == null || CurrentQty <= 0) return;

            var gstBreakdown = _gstService.CalculateGst(
                CurrentQty * CurrentRate, 
                SelectedItem.TaxRate, 
                _userContext.ActiveCompany?.State ?? string.Empty, 
                SelectedVendor?.State ?? _userContext.ActiveCompany?.State ?? string.Empty);

            var pItem = new PurchaseItem
            {
                ItemId = SelectedItem.Id,
                ItemName = SelectedItem.Name,
                Quantity = CurrentQty,
                Rate = CurrentRate,
                TaxRate = SelectedItem.TaxRate,
                TaxAmount = gstBreakdown.totalTax,
                CGST = gstBreakdown.cgst,
                SGST = gstBreakdown.sgst,
                IGST = gstBreakdown.igst,
                Total = (CurrentQty * CurrentRate) + gstBreakdown.totalTax
            };

            CurrentPurchase.Items.Add(pItem);
            UpdateTotals();
            
            // Reset entry fields
            SelectedItem = null;
            ProductSearchText = string.Empty;
            CurrentQty = 1;
            CurrentRate = 0;
        }

        private void UpdateTotals()
        {
            CurrentPurchase.TotalAmount = CurrentPurchase.Items.Sum(i => i.Total);
            CurrentPurchase.TotalTax = CurrentPurchase.Items.Sum(i => i.TaxAmount);
            CurrentPurchase.TotalCGST = CurrentPurchase.Items.Sum(i => i.CGST);
            CurrentPurchase.TotalSGST = CurrentPurchase.Items.Sum(i => i.SGST);
            CurrentPurchase.TotalIGST = CurrentPurchase.Items.Sum(i => i.IGST);
            CurrentPurchase.BalanceAmount = CurrentPurchase.TotalAmount - CurrentPurchase.PaidAmount;
            
            OnPropertyChanged(nameof(CurrentPurchase));
        }

        [RelayCommand]
        public async Task SavePurchaseAsync()
        {
            if (SelectedVendor == null || !CurrentPurchase.Items.Any())
            {
                MessageBox.Show("Please select a vendor and add at least one item.");
                return;
            }

            try
            {
                CurrentPurchase.PartyId = SelectedVendor.Id;
                CurrentPurchase.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentPurchase.PurchaseNumber = $"PUR-{await _purchaseRepository.GetNextPurchaseNumberAsync()}";

                await _purchaseRepository.AddAsync(CurrentPurchase);

                // Update Stock
                foreach (var pItem in CurrentPurchase.Items)
                {
                    var item = await _itemRepository.GetByIdAsync(pItem.ItemId);
                    if (item != null)
                    {
                        item.StockQuantity += pItem.Quantity;
                        await _itemRepository.UpdateAsync(item);
                    }
                }

                // Post to Accounting
                CurrentPurchase.Party = SelectedVendor;
                await _accountingService.PostPurchaseAsync(CurrentPurchase);

                MessageBox.Show($"Purchase {CurrentPurchase.PurchaseNumber} saved successfully!");
                InitializePurchase();
                SelectedVendor = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving purchase: {ex.Message}");
            }
        }
    }
}
