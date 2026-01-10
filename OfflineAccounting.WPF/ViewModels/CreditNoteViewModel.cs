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
    public partial class CreditNoteViewModel : ObservableObject
    {
        private readonly ICreditNoteRepository _creditNoteRepository;
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IItemRepository _itemRepository;
        private readonly IGstService _gstService;
        private readonly IAccountingService _accountingService;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private CreditNote _currentCreditNote = null!;

        [ObservableProperty]
        private ObservableCollection<CreditNote> _creditNotes = new();

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private Party? _selectedParty;

        [ObservableProperty]
        private ObservableCollection<Invoice> _partyInvoices = new();

        [ObservableProperty]
        private Invoice? _selectedInvoice;

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private Item? _selectedItem;

        [ObservableProperty]
        private ObservableCollection<CreditNoteItem> _creditNoteItems = new();

        [ObservableProperty]
        private decimal _returnQty = 1;

        [ObservableProperty]
        private string _reason = string.Empty;

        [ObservableProperty]
        private bool _isEditing = false;

        public CreditNoteViewModel(
            ICreditNoteRepository creditNoteRepository,
            IInvoiceRepository invoiceRepository,
            IPartyRepository partyRepository,
            IItemRepository itemRepository,
            IGstService gstService,
            IAccountingService accountingService,
            IUserContext userContext)
        {
            _creditNoteRepository = creditNoteRepository;
            _invoiceRepository = invoiceRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _gstService = gstService;
            _accountingService = accountingService;
            _userContext = userContext;

            CreateNewCreditNote();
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

        private void CreateNewCreditNote()
        {
            CurrentCreditNote = new CreditNote
            {
                Date = DateTime.Now,
                Status = "Draft",
                Items = new System.Collections.Generic.List<CreditNoteItem>()
            };
            CreditNoteItems = new ObservableCollection<CreditNoteItem>();
            SelectedParty = null;
            SelectedInvoice = null;
            Reason = string.Empty;
            IsEditing = false;
        }

        private async Task LoadDataAsync()
        {
            var parties = await _partyRepository.GetAllAsync();
            Parties = new ObservableCollection<Party>(parties.Where(p => p.Type == Constants.PartyTypes.Customer));

            var items = await _itemRepository.GetAllAsync();
            Items = new ObservableCollection<Item>(items);

            var creditNotes = await _creditNoteRepository.GetAllAsync();
            CreditNotes = new ObservableCollection<CreditNote>(creditNotes.OrderByDescending(c => c.Date));
        }

        partial void OnSelectedPartyChanged(Party? value)
        {
            if (value != null)
            {
                LoadPartyInvoicesAsync(value.Id);
            }
            else
            {
                PartyInvoices.Clear();
            }
        }

        private async void LoadPartyInvoicesAsync(int partyId)
        {
            try
            {
                var invoices = await _invoiceRepository.GetByPartyIdAsync(partyId);
                PartyInvoices = new ObservableCollection<Invoice>(invoices);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading invoices: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        partial void OnSelectedInvoiceChanged(Invoice? value)
        {
            if (value != null)
            {
                CurrentCreditNote.OriginalInvoiceId = value.Id;
                Reason = $"Return against Invoice {value.InvoiceNumber}";
            }
        }

        [RelayCommand]
        public void AddItem()
        {
            if (SelectedItem == null || ReturnQty <= 0) return;

            var rate = SelectedItem.SalePrice;
            var taxableAmount = ReturnQty * rate;
            
            var fromState = _userContext.ActiveCompany?.State ?? string.Empty;
            var toState = SelectedParty?.State ?? string.Empty;
            
            var gstBreakdown = _gstService.CalculateGst(taxableAmount, SelectedItem.TaxRate, fromState, toState);

            var newItem = new CreditNoteItem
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

            CreditNoteItems.Add(newItem);
            UpdateTotals();

            SelectedItem = null;
            ReturnQty = 1;
        }

        [RelayCommand]
        public void RemoveItem(CreditNoteItem item)
        {
            if (item == null) return;
            CreditNoteItems.Remove(item);
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            CurrentCreditNote.Items = CreditNoteItems.ToList();
            CurrentCreditNote.TotalAmount = CreditNoteItems.Sum(i => i.Total);
            CurrentCreditNote.TotalTax = CreditNoteItems.Sum(i => i.TaxAmount);
            CurrentCreditNote.TotalCGST = CreditNoteItems.Sum(i => i.CGST);
            CurrentCreditNote.TotalSGST = CreditNoteItems.Sum(i => i.SGST);
            CurrentCreditNote.TotalIGST = CreditNoteItems.Sum(i => i.IGST);
            OnPropertyChanged(nameof(CurrentCreditNote));
        }

        [RelayCommand]
        public async Task SaveCreditNoteAsync()
        {
            if (SelectedParty == null || !CreditNoteItems.Any())
            {
                MessageBox.Show("Please select a customer and add at least one item.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                CurrentCreditNote.PartyId = SelectedParty.Id;
                CurrentCreditNote.CompanyId = _userContext.ActiveCompany!.Id;
                CurrentCreditNote.Reason = Reason;
                CurrentCreditNote.Status = "Issued";

                // Create clean items for saving
                var itemsToSave = CreditNoteItems.Select(ci => new CreditNoteItem
                {
                    ItemId = ci.ItemId,
                    ItemName = ci.ItemName,
                    Quantity = ci.Quantity,
                    Rate = ci.Rate,
                    TaxRate = ci.TaxRate,
                    TaxAmount = ci.TaxAmount,
                    CGST = ci.CGST,
                    SGST = ci.SGST,
                    IGST = ci.IGST,
                    Total = ci.Total
                }).ToList();

                CurrentCreditNote.Items = itemsToSave;

                if (CurrentCreditNote.Id == 0)
                {
                    CurrentCreditNote.CreditNoteNumber = await _creditNoteRepository.GetNextCreditNoteNumberAsync();
                    await _creditNoteRepository.AddAsync(CurrentCreditNote);

                    // Update stock (add back returned items)
                    foreach (var item in CreditNoteItems)
                    {
                        var stockItem = await _itemRepository.GetByIdAsync(item.ItemId);
                        if (stockItem != null)
                        {
                            stockItem.StockQuantity += item.Quantity;
                            await _itemRepository.UpdateAsync(stockItem);
                        }
                    }
                }
                else
                {
                    await _creditNoteRepository.UpdateAsync(CurrentCreditNote);
                }

                MessageBox.Show($"Credit Note {CurrentCreditNote.CreditNoteNumber} saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                CreateNewCreditNote();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving credit note: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void NewCreditNote()
        {
            CreateNewCreditNote();
        }

        [RelayCommand]
        public async Task LoadCreditNoteAsync(CreditNote creditNote)
        {
            if (creditNote == null) return;

            var loaded = await _creditNoteRepository.GetWithItemsAsync(creditNote.Id);
            if (loaded != null)
            {
                CurrentCreditNote = loaded;
                CreditNoteItems = new ObservableCollection<CreditNoteItem>(loaded.Items);
                SelectedParty = Parties.FirstOrDefault(p => p.Id == loaded.PartyId);
                Reason = loaded.Reason;
                IsEditing = true;
            }
        }
    }
}
