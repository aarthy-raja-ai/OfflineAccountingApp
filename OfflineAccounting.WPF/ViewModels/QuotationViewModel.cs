using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using OfflineAccounting.WPF.Views;
using System.Collections.Generic;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class QuotationViewModel : ObservableObject
    {
        private readonly IQuotationRepository _quotationRepository;
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IItemRepository _itemRepository;
        private readonly IGstService _gstService;
        private readonly IDocumentService _documentService;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private ObservableCollection<QuotationItem> _quotationItems = new();

        [ObservableProperty]
        private Quotation _currentQuotation = null!;

        [ObservableProperty]
        private Party? _selectedParty;

        [ObservableProperty]
        private Item? _selectedItemToAdd;

        [ObservableProperty]
        private decimal _addQuantity = 1;

        [ObservableProperty]
        private bool _isTaxInclusive = false;

        public QuotationViewModel(
            IQuotationRepository quotationRepository,
            IInvoiceRepository invoiceRepository,
            IPartyRepository partyRepository,
            IItemRepository itemRepository,
            IGstService gstService,
            IDocumentService documentService,
            IUserContext userContext,
            IAuditService auditService)
        {
            _quotationRepository = quotationRepository;
            _invoiceRepository = invoiceRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _gstService = gstService;
            _documentService = documentService;
            _userContext = userContext;
            _auditService = auditService;

            QuotationItems = new ObservableCollection<QuotationItem>();
            CreateNewQuotation();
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

        private void CreateNewQuotation()
        {
            CurrentQuotation = new Quotation
            {
                Date = DateTime.Now,
                ValidUntil = DateTime.Now.AddDays(15)
            };
            QuotationItems.Clear();
            SelectedParty = null;
            UpdateTotals();
        }

        private async Task LoadMasterDataAsync()
        {
            var p = await _partyRepository.GetAllAsync();
            Parties = new ObservableCollection<Party>(p);

            var i = await _itemRepository.GetAllAsync();
            Items = new ObservableCollection<Item>(i);
            
            var nextId = await _quotationRepository.GetNextQuotationNumberAsync();
            CurrentQuotation.QuotationNumber = $"QTN-{nextId}";
        }

        [RelayCommand]
        public void AddItem()
        {
            if (SelectedItemToAdd == null || SelectedParty == null) return;

            decimal rate = SelectedItemToAdd.SalePrice;
            decimal quantity = AddQuantity;
            decimal taxRate = SelectedItemToAdd.TaxRate;

            // Calculate based on tax-inclusive or exclusive
            decimal baseAmount, taxAmount, total;
            
            if (IsTaxInclusive)
            {
                // If tax is inclusive, extract tax from the rate
                total = rate * quantity;
                baseAmount = total / (1 + (taxRate / 100));
                taxAmount = total - baseAmount;
            }
            else
            {
                // Tax exclusive (normal calculation)
                baseAmount = rate * quantity;
                taxAmount = baseAmount * (taxRate / 100);
                total = baseAmount + taxAmount;
            }

            var fromState = _userContext.ActiveCompany?.State ?? string.Empty;
            var toState = SelectedParty?.State ?? string.Empty;
            
            // Calculate GST breakdown
            var (cgst, sgst, igst, totalTax) = _gstService.CalculateGst(baseAmount, taxRate, fromState, toState);

            var newItem = new QuotationItem
            {
                ItemId = SelectedItemToAdd.Id,
                Item = SelectedItemToAdd,
                ItemName = SelectedItemToAdd.Name,
                Quantity = quantity,
                Rate = IsTaxInclusive ? baseAmount / quantity : rate,
                TaxRate = taxRate,
                CGST = cgst,
                SGST = sgst,
                IGST = igst,
                TaxAmount = totalTax,
                Total = total
            };

            QuotationItems.Add(newItem);
            UpdateTotals();
            
            SelectedItemToAdd = null;
            AddQuantity = 1;
        }

        private void UpdateTotals()
        {
            CurrentQuotation.TotalAmount = QuotationItems.Sum(x => x.Total);
            CurrentQuotation.TotalTax = QuotationItems.Sum(x => x.TaxAmount);
            CurrentQuotation.TotalCGST = QuotationItems.Sum(x => x.CGST);
            CurrentQuotation.TotalSGST = QuotationItems.Sum(x => x.SGST);
            CurrentQuotation.TotalIGST = QuotationItems.Sum(x => x.IGST);
            CurrentQuotation.Items = QuotationItems.ToList();
            OnPropertyChanged(nameof(CurrentQuotation));
        }

        [RelayCommand]
        public async Task SaveQuotationAsync()
        {
            try
            {
                if (SelectedParty == null)
                {
                    MessageBox.Show("Please select a customer/party.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (QuotationItems.Count == 0)
                {
                    MessageBox.Show("Please add at least one item to the quotation.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_userContext.ActiveCompany == null)
                {
                    MessageBox.Show("No active company selected.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                CurrentQuotation.PartyId = SelectedParty.Id;
                CurrentQuotation.CompanyId = _userContext.ActiveCompany.Id;
                CurrentQuotation.Items = QuotationItems.ToList();
                CurrentQuotation.Status = "Pending";

                await _quotationRepository.AddAsync(CurrentQuotation);
                await _auditService.LogActionAsync("Create", "Quotation", CurrentQuotation.Id.ToString(), $"Quotation {CurrentQuotation.QuotationNumber} for {SelectedParty.Name}");

                MessageBox.Show("Quotation Saved Successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // Show Print Preview
                try
                {
                    var doc = (System.Windows.Documents.FixedDocument)_documentService.CreateQuotationDocument(CurrentQuotation, _userContext.ActiveCompany);
                    var preview = new PrintPreviewWindow(doc);
                    preview.ShowDialog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Quotation saved but print preview failed: {ex.Message}", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                CreateNewQuotation();
                await LoadMasterDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving quotation: {ex.Message}\n\nStack Trace: {ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task ConvertToInvoiceAsync()
        {
            if (CurrentQuotation.Id == 0 || SelectedParty == null || !QuotationItems.Any())
            {
                MessageBox.Show("Please save the quotation first before converting to invoice.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Convert Quotation {CurrentQuotation.QuotationNumber} to Invoice?\n\nThis will create a new invoice with the same items.",
                "Confirm Conversion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                // Create new invoice from quotation
                var invoice = new Invoice
                {
                    Date = DateTime.Now,
                    PartyId = CurrentQuotation.PartyId,
                    CompanyId = CurrentQuotation.CompanyId,
                    TotalAmount = CurrentQuotation.TotalAmount,
                    TotalTax = CurrentQuotation.TotalTax,
                    TotalCGST = CurrentQuotation.TotalCGST,
                    TotalSGST = CurrentQuotation.TotalSGST,
                    TotalIGST = CurrentQuotation.TotalIGST,
                    PaymentMode = "Credit",
                    PaidAmount = 0,
                    BalanceAmount = CurrentQuotation.TotalAmount,
                    Items = QuotationItems.Select(qi => new InvoiceItem
                    {
                        ItemId = qi.ItemId,
                        ItemName = qi.ItemName,
                        Quantity = qi.Quantity,
                        Rate = qi.Rate,
                        TaxRate = qi.TaxRate,
                        TaxAmount = qi.TaxAmount,
                        CGST = qi.CGST,
                        SGST = qi.SGST,
                        IGST = qi.IGST,
                        Total = qi.Total
                    }).ToList()
                };

                // Get next invoice number
                var nextNum = await _invoiceRepository.GetNextInvoiceNumberAsync();
                invoice.InvoiceNumber = $"INV-{nextNum}";

                // Save invoice
                await _invoiceRepository.AddAsync(invoice);

                // Update stock quantities
                foreach (var item in QuotationItems)
                {
                    var stockItem = await _itemRepository.GetByIdAsync(item.ItemId);
                    if (stockItem != null)
                    {
                        stockItem.StockQuantity -= item.Quantity;
                        await _itemRepository.UpdateAsync(stockItem);
                    }
                }

                // Update quotation status
                CurrentQuotation.Status = "Converted";
                await _quotationRepository.UpdateAsync(CurrentQuotation);

                // Log the action
                await _auditService.LogActionAsync("Convert", "Quotation", CurrentQuotation.Id.ToString(), 
                    $"Converted {CurrentQuotation.QuotationNumber} to Invoice {invoice.InvoiceNumber}");

                MessageBox.Show($"Successfully created Invoice {invoice.InvoiceNumber}!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                CreateNewQuotation();
                await LoadMasterDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error converting to invoice: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
