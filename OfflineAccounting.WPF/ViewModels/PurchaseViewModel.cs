using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
using OfflineAccounting.Domain.Models;
using OfflineAccounting.WPF.Views;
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
        private readonly IOcrService _ocrService;

        [ObservableProperty]
        private Purchase _currentPurchase = null!;

        [ObservableProperty]
        private ObservableCollection<Party> _vendors = new();

        [ObservableProperty]
        private Party? _selectedVendor;

        [ObservableProperty]
        private string _vendorSearchText = string.Empty;

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private Item? _selectedItem;

        [ObservableProperty]
        private decimal _currentQty = 1;

        [ObservableProperty]
        private decimal _currentRate;

        partial void OnCurrentQtyChanged(decimal value) => OnPropertyChanged(nameof(CurrentAmount));
        partial void OnCurrentRateChanged(decimal value) => OnPropertyChanged(nameof(CurrentAmount));

        public decimal CurrentAmount => CurrentQty * CurrentRate;

        [ObservableProperty]
        private ObservableCollection<PurchaseItem> _purchaseItems = new();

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
            IUserContext userContext,
            IOcrService ocrService)
        {
            _purchaseRepository = purchaseRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _gstService = gstService;
            _accountingService = accountingService;
            _userContext = userContext;
            _ocrService = ocrService;

            InitializePurchase();
            InitializeAsync();
        }

        private async void InitializeAsync()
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
            PurchaseItems.Clear();
            SelectedItem = null;
            ProductSearchText = string.Empty;
        }

        private async Task LoadMasterDataAsync()
        {
            var parties = await _partyRepository.GetAllAsync();
            Vendors = new ObservableCollection<Party>(parties.Where(p => p.Type == Constants.PartyTypes.Vendor));
            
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

            SubscribeToItemChanges(pItem);
            PurchaseItems.Add(pItem);
            UpdateTotals();
            
            // Reset entry fields
            SelectedItem = null;
            ProductSearchText = string.Empty;
            CurrentQty = 1;
            CurrentRate = 0;
        }

        private void SubscribeToItemChanges(PurchaseItem item)
        {
            item.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName is nameof(PurchaseItem.Quantity) or nameof(PurchaseItem.Rate))
                {
                    RecalculateItemTax(item);
                    UpdateTotals();
                }
            };
        }

        private void RecalculateItemTax(PurchaseItem item)
        {
            if (SelectedVendor == null) return;

            var baseAmount = item.Quantity * item.Rate;
            var gst = _gstService.CalculateGst(
                baseAmount,
                item.TaxRate,
                _userContext.ActiveCompany?.State ?? string.Empty,
                SelectedVendor?.State ?? _userContext.ActiveCompany?.State ?? string.Empty);

            item.CGST = gst.cgst;
            item.SGST = gst.sgst;
            item.IGST = gst.igst;
            item.TaxAmount = gst.totalTax;
            item.Total = baseAmount + gst.totalTax;
        }

        [RelayCommand]
        public void RemoveItem(PurchaseItem item)
        {
            if (item != null)
            {
                PurchaseItems.Remove(item);
                UpdateTotals();
            }
        }

        private void UpdateTotals()
        {
            CurrentPurchase.Items = PurchaseItems.ToList();
            CurrentPurchase.TotalAmount = CurrentPurchase.Items.Sum(i => i.Total);
            CurrentPurchase.TotalTax = CurrentPurchase.Items.Sum(i => i.TaxAmount);
            CurrentPurchase.TotalCGST = CurrentPurchase.Items.Sum(i => i.CGST);
            CurrentPurchase.TotalSGST = CurrentPurchase.Items.Sum(i => i.SGST);
            CurrentPurchase.TotalIGST = CurrentPurchase.Items.Sum(i => i.IGST);
            CurrentPurchase.BalanceAmount = CurrentPurchase.TotalAmount - CurrentPurchase.PaidAmount;
            
            OnPropertyChanged(nameof(CurrentPurchase));
        }

        [RelayCommand]
        public async Task QuickAddVendorAsync()
        {
            if (string.IsNullOrWhiteSpace(VendorSearchText))
            {
                MessageBox.Show("Please enter a vendor name to add.");
                return;
            }

            var newVendor = new Party
            {
                Name = VendorSearchText,
                Type = Constants.PartyTypes.Vendor,
                CompanyId = _userContext.ActiveCompany!.Id,
                State = _userContext.ActiveCompany?.State ?? "Tamil Nadu"
            };

            await _partyRepository.AddAsync(newVendor);
            await LoadMasterDataAsync();
            SelectedVendor = Vendors.FirstOrDefault(v => v.Name == newVendor.Name);
            
            MessageBox.Show($"Vendor '{newVendor.Name}' added successfully!");
        }

        [RelayCommand]
        public async Task SavePurchaseAsync()
        {
            if (SelectedVendor == null)
            {
                if (!string.IsNullOrWhiteSpace(VendorSearchText))
                {
                    var result = MessageBox.Show($"Vendor '{VendorSearchText}' not found. Do you want to add it as a new vendor?", "Quick Add", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        await QuickAddVendorAsync();
                    }
                    else return;
                }
                else
                {
                    MessageBox.Show("Please select a vendor.");
                    return;
                }
            }

            if (!CurrentPurchase.Items.Any())
            {
                MessageBox.Show("Please add at least one item.");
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

        [RelayCommand]
        public async Task ScanBillAsync()
        {
            try
            {
                // Check if OCR is available
                var isAvailable = await _ocrService.IsOcrAvailableAsync();
                if (!isAvailable)
                {
                    ThemedMessageBox.ShowWarning(
                        "OCR is not available on this system. Please ensure Windows 10 or later with OCR language packs installed.",
                        "OCR Not Available");
                    return;
                }

                // Open file picker
                var openFileDialog = new OpenFileDialog
                {
                    Title = "Select Purchase Bill / Invoice Image",
                    Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.tiff|All Files|*.*",
                    Multiselect = false
                };

                if (openFileDialog.ShowDialog() != true)
                    return;

                var imagePath = openFileDialog.FileName;

                // Show themed loading dialog
                var loadingDialog = new LoadingDialog(
                    "Scanning bill... This may take a few seconds.",
                    "Scanning Bill",
                    "📷");

                PurchaseOcrData? ocrResult = null;

                // Run OCR in background while showing loading dialog
                loadingDialog.Loaded += async (s, e) =>
                {
                    try
                    {
                        ocrResult = await _ocrService.ParsePurchaseBillAsync(imagePath);
                    }
                    finally
                    {
                        loadingDialog.Dispatcher.Invoke(() => loadingDialog.Close());
                    }
                };

                loadingDialog.ShowDialog();

                if (ocrResult == null || string.IsNullOrWhiteSpace(ocrResult.RawText))
                {
                    ThemedMessageBox.ShowWarning(
                        "Could not extract text from the image. Please ensure the image is clear and readable.",
                        "OCR Failed");
                    return;
                }

                // Show themed OCR result dialog
                var resultDialog = new OcrResultDialog(ocrResult);
                resultDialog.ShowDialog();

                if (resultDialog.IsApplied)
                {
                    ApplyOcrData(ocrResult);
                }
            }
            catch (Exception ex)
            {
                ThemedMessageBox.ShowError($"Error scanning bill: {ex.Message}", "OCR Error");
            }
        }

        private void ApplyOcrData(PurchaseOcrData ocrData)
        {
            // Apply supplier name
            if (!string.IsNullOrWhiteSpace(ocrData.SupplierName))
            {
                VendorSearchText = ocrData.SupplierName;
                // Try to find matching vendor
                var matchingVendor = Vendors.FirstOrDefault(v => 
                    v.Name?.Contains(ocrData.SupplierName, StringComparison.OrdinalIgnoreCase) == true);
                if (matchingVendor != null)
                {
                    SelectedVendor = matchingVendor;
                }
            }

            // Apply bill number (stored as ReferenceNumber in Purchase entity)
            if (!string.IsNullOrWhiteSpace(ocrData.BillNumber))
            {
                CurrentPurchase.ReferenceNumber = ocrData.BillNumber;
            }

            // Apply date
            if (ocrData.BillDate.HasValue)
            {
                CurrentPurchase.Date = ocrData.BillDate.Value;
            }

            // Notify UI of changes
            OnPropertyChanged(nameof(CurrentPurchase));
            OnPropertyChanged(nameof(VendorSearchText));

            ThemedMessageBox.ShowSuccess(
                "OCR data applied! Please verify and complete the remaining fields.",
                "Data Applied");
        }
    }
}
