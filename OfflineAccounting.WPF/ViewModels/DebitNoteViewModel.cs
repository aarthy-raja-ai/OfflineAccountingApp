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
    public partial class DebitNoteViewModel : ObservableObject
    {
        private readonly IDebitNoteRepository _debitNoteRepository;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IItemRepository _itemRepository;
        private readonly IGstService _gstService;
        private readonly IAccountingService _accountingService;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private DebitNote _currentDebitNote = null!;

        [ObservableProperty]
        private ObservableCollection<DebitNote> _debitNotes = new();

        [ObservableProperty]
        private ObservableCollection<Party> _vendors = new();

        [ObservableProperty]
        private Party? _selectedVendor;

        [ObservableProperty]
        private ObservableCollection<Purchase> _vendorPurchases = new();

        [ObservableProperty]
        private Purchase? _selectedPurchase;

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private Item? _selectedItem;

        [ObservableProperty]
        private ObservableCollection<DebitNoteItem> _debitNoteItems = new();

        [ObservableProperty]
        private decimal _returnQty = 1;

        [ObservableProperty]
        private string _reason = string.Empty;

        [ObservableProperty]
        private bool _isEditing = false;

        public DebitNoteViewModel(
            IDebitNoteRepository debitNoteRepository,
            IPurchaseRepository purchaseRepository,
            IPartyRepository partyRepository,
            IItemRepository itemRepository,
            IGstService gstService,
            IAccountingService accountingService,
            IUserContext userContext)
        {
            _debitNoteRepository = debitNoteRepository;
            _purchaseRepository = purchaseRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _gstService = gstService;
            _accountingService = accountingService;
            _userContext = userContext;

            CreateNewDebitNote();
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
                MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CreateNewDebitNote()
        {
            CurrentDebitNote = new DebitNote
            {
                Date = DateTime.Now,
                Status = "Draft",
                Items = new System.Collections.Generic.List<DebitNoteItem>()
            };
            DebitNoteItems = new ObservableCollection<DebitNoteItem>();
            SelectedVendor = null;
            SelectedPurchase = null;
            Reason = string.Empty;
            IsEditing = false;
        }

        private async Task LoadDataAsync()
        {
            var parties = await _partyRepository.GetAllAsync();
            Vendors = new ObservableCollection<Party>(parties.Where(p => p.Type == Constants.PartyTypes.Vendor));

            var items = await _itemRepository.GetAllAsync();
            Items = new ObservableCollection<Item>(items);

            var debitNotes = await _debitNoteRepository.GetAllAsync();
            DebitNotes = new ObservableCollection<DebitNote>(debitNotes.OrderByDescending(d => d.Date));
        }

        partial void OnSelectedVendorChanged(Party? value)
        {
            if (value != null)
            {
                LoadVendorPurchasesAsync(value.Id);
            }
            else
            {
                VendorPurchases.Clear();
            }
        }

        private async void LoadVendorPurchasesAsync(int vendorId)
        {
            try
            {
                var purchases = await _purchaseRepository.GetByPartyIdAsync(vendorId);
                VendorPurchases = new ObservableCollection<Purchase>(purchases);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading purchases: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        partial void OnSelectedPurchaseChanged(Purchase? value)
        {
            if (value != null)
            {
                CurrentDebitNote.OriginalPurchaseId = value.Id;
                Reason = $"Return against Purchase {value.PurchaseNumber}";
            }
        }

        [RelayCommand]
        public void AddItem()
        {
            if (SelectedItem == null || ReturnQty <= 0) return;

            var rate = SelectedItem.PurchasePrice;
            var taxableAmount = ReturnQty * rate;
            
            var fromState = _userContext.ActiveCompany?.State ?? string.Empty;
            var toState = SelectedVendor?.State ?? string.Empty;
            
            var gstBreakdown = _gstService.CalculateGst(taxableAmount, SelectedItem.TaxRate, fromState, toState);

            var newItem = new DebitNoteItem
            {
                ItemId = SelectedItem.Id,
                ItemName = SelectedItem.Name,
                Quantity = ReturnQty,
                Rate = rate,
                TaxRate = SelectedItem.TaxRate,
                TaxAmount = gstBreakdown.totalTax,
                CGST = gstBreakdown.cgst,
                SGST = gstBreakdown.sgst,
                IGST = gstBreakdown.igst,
                Total = taxableAmount + gstBreakdown.totalTax
            };

            DebitNoteItems.Add(newItem);
            UpdateTotals();

            SelectedItem = null;
            ReturnQty = 1;
        }

        [RelayCommand]
        public void RemoveItem(DebitNoteItem item)
        {
            if (item == null) return;
            DebitNoteItems.Remove(item);
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            CurrentDebitNote.Items = DebitNoteItems.ToList();
            CurrentDebitNote.TotalAmount = DebitNoteItems.Sum(i => i.Total);
            CurrentDebitNote.TotalTax = DebitNoteItems.Sum(i => i.TaxAmount);
            CurrentDebitNote.TotalCGST = DebitNoteItems.Sum(i => i.CGST);
            CurrentDebitNote.TotalSGST = DebitNoteItems.Sum(i => i.SGST);
            CurrentDebitNote.TotalIGST = DebitNoteItems.Sum(i => i.IGST);
            OnPropertyChanged(nameof(CurrentDebitNote));
        }

        [RelayCommand]
        public async Task SaveDebitNoteAsync()
        {
            if (SelectedVendor == null || !DebitNoteItems.Any())
            {
                MessageBox.Show("Please select a vendor and add at least one item.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                CurrentDebitNote.PartyId = SelectedVendor.Id;
                CurrentDebitNote.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentDebitNote.Reason = Reason;
                CurrentDebitNote.Status = "Issued";

                // Create clean items for saving
                var itemsToSave = DebitNoteItems.Select(di => new DebitNoteItem
                {
                    ItemId = di.ItemId,
                    ItemName = di.ItemName,
                    Quantity = di.Quantity,
                    Rate = di.Rate,
                    TaxRate = di.TaxRate,
                    TaxAmount = di.TaxAmount,
                    CGST = di.CGST,
                    SGST = di.SGST,
                    IGST = di.IGST,
                    Total = di.Total
                }).ToList();

                CurrentDebitNote.Items = itemsToSave;

                if (CurrentDebitNote.Id == 0)
                {
                    CurrentDebitNote.DebitNoteNumber = await _debitNoteRepository.GetNextDebitNoteNumberAsync();
                    await _debitNoteRepository.AddAsync(CurrentDebitNote);

                    // Update stock (reduce returned items from inventory since they're going back to vendor)
                    foreach (var item in DebitNoteItems)
                    {
                        var stockItem = await _itemRepository.GetByIdAsync(item.ItemId);
                        if (stockItem != null)
                        {
                            stockItem.StockQuantity -= item.Quantity;
                            await _itemRepository.UpdateAsync(stockItem);
                        }
                    }
                }
                else
                {
                    await _debitNoteRepository.UpdateAsync(CurrentDebitNote);
                }

                MessageBox.Show($"Debit Note {CurrentDebitNote.DebitNoteNumber} saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                CreateNewDebitNote();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving debit note: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void NewDebitNote()
        {
            CreateNewDebitNote();
        }

        [RelayCommand]
        public async Task LoadDebitNoteAsync(DebitNote debitNote)
        {
            if (debitNote == null) return;

            var loaded = await _debitNoteRepository.GetWithItemsAsync(debitNote.Id);
            if (loaded != null)
            {
                CurrentDebitNote = loaded;
                DebitNoteItems = new ObservableCollection<DebitNoteItem>(loaded.Items);
                SelectedVendor = Vendors.FirstOrDefault(v => v.Id == loaded.PartyId);
                Reason = loaded.Reason;
                IsEditing = true;
            }
        }
    }
}
