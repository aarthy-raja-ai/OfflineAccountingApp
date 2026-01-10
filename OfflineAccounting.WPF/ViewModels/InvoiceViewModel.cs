using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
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
    public partial class InvoiceViewModel : ObservableObject
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IItemRepository _itemRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IInvoiceEditHistoryRepository _editHistoryRepository;
        private readonly IGstService _gstService;
        private readonly IDocumentService _documentService;
        private readonly IAccountingService _accountingService;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;
        private readonly IPdfService _pdfService;

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private ObservableCollection<Item> _items = new();

        [ObservableProperty]
        private ObservableCollection<InvoiceItem> _invoiceItems;

        [ObservableProperty]
        private decimal _paidAmount;

        [ObservableProperty]
        private Invoice _currentInvoice = null!;

        [ObservableProperty]
        private bool _isEditing;

        [ObservableProperty]
        private Party? _selectedParty;

        [ObservableProperty]
        private Item? _selectedItemToAdd;

        [ObservableProperty]
        private decimal _addQuantity = 1;

        [ObservableProperty]
        private string _barcodeSearch = string.Empty;

        [ObservableProperty]
        private bool _isTaxInclusive = false;

        [ObservableProperty]
        private string _productSearchText = string.Empty;

        [ObservableProperty]
        private bool _showProductSuggestions = false;

        [ObservableProperty]
        private ObservableCollection<Item> _filteredItems = new();

        [ObservableProperty]
        private string _partySearchText = string.Empty;

        public decimal CurrentAddAmount 
        {
            get
            {
                if (SelectedItemToAdd == null) return 0;
                decimal rate = SelectedItemToAdd.SalePrice;
                return AddQuantity * rate;
            }
        }

        // Computed properties for UI bindings
        public decimal SubTotal => CurrentInvoice?.Items?.Sum(i => i.Rate * i.Quantity) ?? 0;
        public decimal TotalDiscount => CurrentInvoice?.Items?.Sum(i => i.Discount) ?? 0;
        public decimal CGST => CurrentInvoice?.TotalCGST ?? 0;
        public decimal SGST => CurrentInvoice?.TotalSGST ?? 0;
        public decimal TotalAmount => CurrentInvoice?.TotalAmount ?? 0;
        public decimal BalanceAmount => CurrentInvoice?.BalanceAmount ?? 0;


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

            FilteredItems.Clear();
            foreach (var item in matches)
            {
                FilteredItems.Add(item);
            }

            ShowProductSuggestions = FilteredItems.Count > 0;
        }

        partial void OnSelectedItemToAddChanged(Item? value)
        {
            if (value != null)
            {
                ProductSearchText = value.Name ?? string.Empty;
                ShowProductSuggestions = false;
            }
            OnPropertyChanged(nameof(CurrentAddAmount));
        }

        partial void OnAddQuantityChanged(decimal value) => OnPropertyChanged(nameof(CurrentAddAmount));

        public InvoiceViewModel(
            IInvoiceRepository invoiceRepository, 
            IPartyRepository partyRepository, 
            IItemRepository itemRepository,
            IPaymentRepository paymentRepository,
            IInvoiceEditHistoryRepository editHistoryRepository,
            IGstService gstService,
            IDocumentService documentService,
            IAccountingService accountingService,
            IUserContext userContext,
            IAuditService auditService,
            IPdfService pdfService)
        {
            _invoiceRepository = invoiceRepository;
            _partyRepository = partyRepository;
            _itemRepository = itemRepository;
            _paymentRepository = paymentRepository;
            _editHistoryRepository = editHistoryRepository;
            _gstService = gstService;
            _documentService = documentService;
            _accountingService = accountingService;
            _userContext = userContext;
            _auditService = auditService;
            _pdfService = pdfService;

            InvoiceItems = new ObservableCollection<InvoiceItem>();
            CreateNewInvoice();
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
                MessageBox.Show($"Failed to load data: {ex.Message}", "Initialization Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        partial void OnPaidAmountChanged(decimal value)
        {
            if (CurrentInvoice != null)
            {
                CurrentInvoice.PaidAmount = value;
                UpdateBalance();
            }
        }

        private void CreateNewInvoice()
        {
            IsEditing = false;
            CurrentInvoice = new Invoice
            {
                Date = DateTime.Now,
                PaymentMode = Constants.PaymentModes.Cash
            };
            PaidAmount = 0;
            InvoiceItems.Clear();
            SelectedParty = null;
            SelectedItemToAdd = null;
            ProductSearchText = string.Empty;
            UpdateTotals();
        }

        public async Task LoadInvoiceForEdit(int invoiceId)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
            if (invoice == null) return;

            IsEditing = true;
            CurrentInvoice = invoice;
            PaidAmount = invoice.PaidAmount;
            
            // Load items
            InvoiceItems.Clear();
                foreach (var item in CurrentInvoice.Items)
                {
                    SubscribeToItemChanges(item);
                    InvoiceItems.Add(item);
                }

            // Load party
            await LoadMasterDataAsync();
            SelectedParty = Parties.FirstOrDefault(p => p.Id == invoice.PartyId);
        }

        private async Task LoadMasterDataAsync()
        {
            var p = await _partyRepository.GetAllAsync();
            Parties = new ObservableCollection<Party>(p);

            var i = await _itemRepository.GetAllAsync();
            Items = new ObservableCollection<Item>(i);
            
            if (!IsEditing)
            {
                // Generate basic Invoice No
                var nextId = await _invoiceRepository.GetNextInvoiceNumberAsync();
                CurrentInvoice.InvoiceNumber = $"INV-{nextId:0000}";
            }
        }

        [RelayCommand]
        public void AddItem()
        {
            if (SelectedItemToAdd == null || SelectedParty == null) 
            {
                MessageBox.Show("Please select Party and Item first.");
                return;
            }

            decimal rate = SelectedItemToAdd.SalePrice;
            decimal taxRate = SelectedItemToAdd.TaxRate;
            decimal total;
            decimal baseAmount;
            decimal taxAmount;

            if (IsTaxInclusive)
            {
                // rate is the final price per unit
                total = AddQuantity * rate;
                baseAmount = total / (1 + (taxRate / 100));
                taxAmount = total - baseAmount;
            }
            else
            {
                // rate is the base price per unit
                baseAmount = AddQuantity * rate;
                taxAmount = baseAmount * (taxRate / 100);
                total = baseAmount + taxAmount;
            }

            var gst = _gstService.CalculateGst(
                baseAmount,
                taxRate,
                _userContext.ActiveCompany?.State ?? "TN",
                SelectedParty?.State ?? "TN");

            var newItem = new InvoiceItem
            {
                ItemId = SelectedItemToAdd.Id,
                Item = SelectedItemToAdd,
                ItemName = SelectedItemToAdd.Name,
                Description = SelectedItemToAdd.Name, // Use Name as description if missing
                HSNCode = SelectedItemToAdd.HSNCode,
                Quantity = AddQuantity,
                Rate = SelectedItemToAdd.SalePrice,
                TaxRate = SelectedItemToAdd.TaxRate,
                TaxAmount = gst.totalTax,
                CGST = gst.cgst,
                SGST = gst.sgst,
                IGST = gst.igst,
                Total = baseAmount + gst.totalTax
            };

            // Subscribe to changes for real-time tax calculation
            SubscribeToItemChanges(newItem);

            InvoiceItems.Add(newItem);
            UpdateTotals();
            
            // Reset input
            SelectedItemToAdd = null;
            AddQuantity = 1;
        }

        [RelayCommand]
        public void RemoveItem(object? parameter)
        {
            if (parameter is InvoiceItem item)
            {
                InvoiceItems.Remove(item);
                UpdateTotals();
            }
        }

        [RelayCommand]
        public void SearchByBarcode()
        {
            if (string.IsNullOrWhiteSpace(BarcodeSearch)) return;

            var item = Items.FirstOrDefault(i => i.Barcode == BarcodeSearch);
            if (item != null)
            {
                SelectedItemToAdd = item;
                AddItem();
                BarcodeSearch = string.Empty;
            }
            else
            {
                // Optionally show a small toast or beep
                BarcodeSearch = string.Empty;
            }
        }

        private void SubscribeToItemChanges(InvoiceItem item)
        {
            item.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName is nameof(InvoiceItem.Quantity) or nameof(InvoiceItem.Rate) or nameof(InvoiceItem.Discount))
                {
                    RecalculateItemTax(item);
                    UpdateTotals();
                }
            };
        }

        private void RecalculateItemTax(InvoiceItem item)
        {
            if (SelectedParty == null) return;
            
            var baseAmount = (item.Quantity * item.Rate) - item.Discount;
            var gst = _gstService.CalculateGst(
                baseAmount,
                item.TaxRate,
                _userContext.ActiveCompany?.State ?? "TN",
                SelectedParty?.State ?? "TN");
            
            item.CGST = gst.cgst;
            item.SGST = gst.sgst;
            item.IGST = gst.igst;
            item.TaxAmount = gst.totalTax;
            item.Total = baseAmount + gst.totalTax;
        }

        private void UpdateTotals()
        {
            // First sync the items collection so GST service can read them
            CurrentInvoice.Items = InvoiceItems.ToList();
            
            // Now calculate totals using the synced items
            _gstService.UpdateInvoiceTotals(CurrentInvoice);
            CurrentInvoice.BalanceAmount = CurrentInvoice.TotalAmount - CurrentInvoice.PaidAmount;
            
            // Force UI refresh for all computed properties
            OnPropertyChanged(nameof(CurrentInvoice));
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(TotalDiscount));
            OnPropertyChanged(nameof(CGST));
            OnPropertyChanged(nameof(SGST));
            OnPropertyChanged(nameof(TotalAmount));
            OnPropertyChanged(nameof(BalanceAmount));
        }

        [RelayCommand]
        public void UpdateBalance()
        {
            CurrentInvoice.BalanceAmount = CurrentInvoice.TotalAmount - CurrentInvoice.PaidAmount;
            OnPropertyChanged(nameof(CurrentInvoice));
            OnPropertyChanged(nameof(BalanceAmount));
        }

        [RelayCommand]
        public async Task QuickAddPartyAsync()
        {
            if (string.IsNullOrWhiteSpace(PartySearchText))
            {
                MessageBox.Show("Please enter a party name to add.");
                return;
            }

            var newParty = new Party
            {
                Name = PartySearchText,
                Type = Constants.PartyTypes.Customer,
                CompanyId = _userContext.ActiveCompany!.Id,
                State = _userContext.ActiveCompany?.State ?? "Tamil Nadu"
            };

            await _partyRepository.AddAsync(newParty);
            await LoadMasterDataAsync();
            SelectedParty = Parties.FirstOrDefault(p => p.Name == newParty.Name);
            
            MessageBox.Show($"Party '{newParty.Name}' added successfully!");
        }

        [RelayCommand]
        public async Task SaveInvoiceAsync()
        {
            if (SelectedParty == null)
            {
                if (!string.IsNullOrWhiteSpace(PartySearchText))
                {
                    var result = MessageBox.Show($"Party '{PartySearchText}' not found. Do you want to add it as a new customer?", "Quick Add", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        await QuickAddPartyAsync();
                    }
                    else return;
                }
                else
                {
                    MessageBox.Show("Please select a Party.");
                    return;
                }
            }
            
            if (InvoiceItems.Count == 0)
            {
                MessageBox.Show("Please add items.");
                return;
            }

            try
            {
                CurrentInvoice.PartyId = SelectedParty.Id;
                CurrentInvoice.CompanyId = _userContext.ActiveCompany!.Id;
                
                // Track original state for edit history if editing
                Invoice? originalInvoice = null;
                if (IsEditing)
                {
                    originalInvoice = await _invoiceRepository.GetByIdAsync(CurrentInvoice.Id);
                    
                    // Revert old stock before applying new updates
                    if (originalInvoice != null)
                    {
                        foreach (var item in originalInvoice.Items)
                        {
                            var itemEntity = await _itemRepository.GetByIdAsync(item.ItemId);
                            if (itemEntity != null)
                            {
                                itemEntity.StockQuantity += item.Quantity;
                                await _itemRepository.UpdateAsync(itemEntity);
                            }
                        }
                    }
                }

                // Create clean list of InvoiceItems
                var itemsToSave = InvoiceItems.Select(ii => new InvoiceItem
                {
                    Id = IsEditing ? ii.Id : 0,
                    InvoiceId = IsEditing ? CurrentInvoice.Id : 0,
                    ItemId = ii.ItemId,
                    ItemName = ii.ItemName,
                    Description = ii.Description,
                    HSNCode = ii.HSNCode,
                    Quantity = ii.Quantity,
                    Rate = ii.Rate,
                    TaxRate = ii.TaxRate,
                    TaxAmount = ii.TaxAmount,
                    Discount = ii.Discount,
                    CGST = ii.CGST,
                    SGST = ii.SGST,
                    IGST = ii.IGST,
                    Total = ii.Total
                }).ToList();
                
                CurrentInvoice.Items = itemsToSave;
                
                // Finalize totals
                UpdateTotals();

                if (IsEditing)
                {
                    await _invoiceRepository.UpdateAsync(CurrentInvoice);
                    await LogEditHistory(originalInvoice, CurrentInvoice);
                }
                else
                {
                    await _invoiceRepository.AddAsync(CurrentInvoice);
                }

                // Adjust Payment
                // Simple logic: if editing, we might need to update the payment link. 
                // For now, if editing, we'll search for first payment linked to this invoice and update it.
                if (CurrentInvoice.PaidAmount > 0)
                {
                    var existingPayments = await _paymentRepository.GetByInvoiceIdAsync(CurrentInvoice.Id);
                    var existingPayment = existingPayments.FirstOrDefault();
                    if (existingPayment != null)
                    {
                        existingPayment.Amount = CurrentInvoice.PaidAmount;
                        existingPayment.Date = CurrentInvoice.Date;
                        existingPayment.Mode = CurrentInvoice.PaymentMode ?? Constants.PaymentModes.Cash;
                        await _paymentRepository.UpdateAsync(existingPayment);
                    }
                    else
                    {
                        var payment = new Payment
                        {
                            Date = CurrentInvoice.Date,
                            PartyId = CurrentInvoice.PartyId,
                            InvoiceId = CurrentInvoice.Id,
                            Amount = CurrentInvoice.PaidAmount,
                            Mode = CurrentInvoice.PaymentMode ?? Constants.PaymentModes.Cash,
                            Type = Constants.PaymentTypes.Receipt,
                            CompanyId = CurrentInvoice.CompanyId,
                            Remarks = $"Payment for Invoice {CurrentInvoice.InvoiceNumber}"
                        };
                        await _paymentRepository.AddAsync(payment);
                    }
                }

                // Update Accounting
                await _accountingService.PostInvoiceAsync(CurrentInvoice);

                // Update Stock with new quantities
                foreach(var line in InvoiceItems)
                {
                    var itemEntity = await _itemRepository.GetByIdAsync(line.ItemId);
                    if(itemEntity != null)
                    {
                        itemEntity.StockQuantity -= line.Quantity;
                        await _itemRepository.UpdateAsync(itemEntity);
                    }
                }

                // Audit Log
                string action = IsEditing ? "Update" : "Create";
                await _auditService.LogActionAsync(action, "Invoice", CurrentInvoice.Id.ToString(), $"Invoice {CurrentInvoice.InvoiceNumber} for {SelectedParty.Name}");

                // Show Print Preview
                var doc = (FixedDocument)_documentService.CreateInvoiceDocument(CurrentInvoice, _userContext.ActiveCompany!);
                var preview = new PrintPreviewWindow(doc);
                preview.ShowDialog();

                MessageBox.Show($"Invoice {(IsEditing ? "Updated" : "Saved")} successfully!");
                CreateNewInvoice();
                await LoadMasterDataAsync();
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException != null ? $"\nInner Error: {ex.InnerException.Message}" : "";
                MessageBox.Show($"Failed to save invoice: {ex.Message}{inner}");
            }
        }

        private async Task LogEditHistory(Invoice? old, Invoice updated)
        {
            if (old == null) return;

            if (old.TotalAmount != updated.TotalAmount)
            {
                await _editHistoryRepository.AddAsync(new InvoiceEditHistory
                {
                    InvoiceId = updated.Id,
                    FieldName = "TotalAmount",
                    OldValue = old.TotalAmount.ToString(),
                    NewValue = updated.TotalAmount.ToString(),
                    EditedAt = DateTime.Now,
                    EditedBy = _userContext.CurrentUser?.Username,
                    CompanyId = updated.CompanyId
                });
            }

            if (old.PaidAmount != updated.PaidAmount)
            {
                await _editHistoryRepository.AddAsync(new InvoiceEditHistory
                {
                    InvoiceId = updated.Id,
                    FieldName = "PaidAmount",
                    OldValue = old.PaidAmount.ToString(),
                    NewValue = updated.PaidAmount.ToString(),
                    EditedAt = DateTime.Now,
                    EditedBy = _userContext.CurrentUser?.Username,
                    CompanyId = updated.CompanyId
                });
            }

            // Note: In a real app we'd also log item changes, but for now we log major fields.
        }

        [RelayCommand]
        public async Task ExportToPdfAsync()
        {
            if (CurrentInvoice == null || CurrentInvoice.Id == 0)
            {
                MessageBox.Show("Please save the invoice first before exporting to PDF.", "Export", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Get full invoice with party
                var invoice = await _invoiceRepository.GetByIdAsync(CurrentInvoice.Id);
                if (invoice == null)
                {
                    MessageBox.Show("Invoice not found.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var company = _userContext.ActiveCompany!;
                var filePath = await _pdfService.GenerateInvoicePdfAsync(invoice, company);
                
                var result = MessageBox.Show($"PDF saved to:\n{filePath}\n\nWould you like to open it?", 
                    "PDF Generated", MessageBoxButton.YesNo, MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    _pdfService.OpenPdf(filePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task SaveAndExportPdfAsync()
        {
            // First save the invoice
            await SaveInvoiceAsync();
            
            // If save was successful (invoice has an ID), export to PDF
            if (CurrentInvoice?.Id > 0)
            {
                await ExportToPdfAsync();
            }
        }

        [RelayCommand]
        public void FocusSuggestions()
        {
            // This is matched by the View to set focus to the suggestions list
            // The view handles the actual focus logic
        }
    }
}
