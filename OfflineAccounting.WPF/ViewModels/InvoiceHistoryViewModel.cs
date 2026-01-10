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
    public partial class InvoiceHistoryViewModel : ObservableObject
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IUserContext _userContext;
        private readonly IDocumentService _documentService;
        private readonly IPdfService _pdfService;

        [ObservableProperty]
        private ObservableCollection<Invoice> _invoices = new();

        [ObservableProperty]
        private ObservableCollection<Invoice> _filteredInvoices = new();

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private Invoice? _selectedInvoice;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private DateTime? _fromDate;

        [ObservableProperty]
        private DateTime? _toDate;

        [ObservableProperty]
        private Party? _selectedPartyFilter;

        [ObservableProperty]
        private string _selectedStatusFilter = "All";

        [ObservableProperty]
        private bool _isLoading;

        public Action<Invoice>? OnEditRequested { get; set; }

        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            "All", "Paid", "Unpaid", "Partial"
        };

        public InvoiceHistoryViewModel(
            IInvoiceRepository invoiceRepository,
            IPartyRepository partyRepository,
            IUserContext userContext,
            IDocumentService documentService,
            IPdfService pdfService)
        {
            _invoiceRepository = invoiceRepository;
            _partyRepository = partyRepository;
            _userContext = userContext;
            _documentService = documentService;
            _pdfService = pdfService;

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
                MessageBox.Show($"Error loading invoice history: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                var parties = await _partyRepository.GetAllAsync();
                Parties = new ObservableCollection<Party>(parties);

                var invoices = await _invoiceRepository.GetAllAsync();
                Invoices = new ObservableCollection<Invoice>(invoices.OrderByDescending(i => i.Date));
                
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
        partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

        [RelayCommand]
        public void ApplyFilters()
        {
            var filtered = Invoices.AsEnumerable();

            // Text search (invoice number or party name)
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.ToLowerInvariant();
                filtered = filtered.Where(i =>
                    (i.InvoiceNumber?.ToLowerInvariant().Contains(search) ?? false) ||
                    (i.Party?.Name?.ToLowerInvariant().Contains(search) ?? false));
            }

            // Date range filter
            if (FromDate.HasValue)
            {
                filtered = filtered.Where(i => i.Date >= FromDate.Value);
            }
            if (ToDate.HasValue)
            {
                filtered = filtered.Where(i => i.Date <= ToDate.Value.AddDays(1));
            }

            // Party filter
            if (SelectedPartyFilter != null)
            {
                filtered = filtered.Where(i => i.PartyId == SelectedPartyFilter.Id);
            }

            // Status filter
            if (SelectedStatusFilter != "All")
            {
                filtered = SelectedStatusFilter switch
                {
                    "Paid" => filtered.Where(i => i.BalanceAmount <= 0),
                    "Unpaid" => filtered.Where(i => i.PaidAmount <= 0),
                    "Partial" => filtered.Where(i => i.PaidAmount > 0 && i.BalanceAmount > 0),
                    _ => filtered
                };
            }

            FilteredInvoices = new ObservableCollection<Invoice>(filtered);
        }

        [RelayCommand]
        public void ClearFilters()
        {
            SearchText = string.Empty;
            FromDate = DateTime.Today.AddDays(-30);
            ToDate = DateTime.Today;
            SelectedPartyFilter = null;
            SelectedStatusFilter = "All";
            ApplyFilters();
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            await LoadDataAsync();
        }

        [RelayCommand]
        public void EditInvoice()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to edit.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            OnEditRequested?.Invoke(SelectedInvoice);
        }

        [RelayCommand]
        public void ViewInvoice()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to view.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                var doc = _documentService.CreateInvoiceDocument(SelectedInvoice, _userContext.ActiveCompany!);
                var preview = new Views.PrintPreviewWindow((System.Windows.Documents.FixedDocument)doc);
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error viewing invoice: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task ExportToPdfAsync()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to export.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "PDF Files|*.pdf",
                    FileName = $"Invoice_{SelectedInvoice.InvoiceNumber}.pdf"
                };

                if (dialog.ShowDialog() == true)
                {
                    await _pdfService.GenerateInvoicePdfAsync(SelectedInvoice, _userContext.ActiveCompany!, dialog.FileName);
                    MessageBox.Show("PDF exported successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void ReprintInvoice()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to print.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                var doc = (System.Windows.Documents.FixedDocument)_documentService.CreateInvoiceDocument(SelectedInvoice, _userContext.ActiveCompany!);
                
                // Open print dialog directly
                var printDialog = new System.Windows.Controls.PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    printDialog.PrintDocument(doc.DocumentPaginator, $"Invoice {SelectedInvoice.InvoiceNumber}");
                    MessageBox.Show("Invoice sent to printer!", "Print", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing invoice: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteInvoiceAsync()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to delete.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete Invoice {SelectedInvoice.InvoiceNumber}?\n\nThis action cannot be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await _invoiceRepository.DeleteAsync(SelectedInvoice.Id);
                Invoices.Remove(SelectedInvoice);
                ApplyFilters();
                MessageBox.Show("Invoice deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting invoice: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task RecordPaymentAsync()
        {
            if (SelectedInvoice == null)
            {
                MessageBox.Show("Please select an invoice to record a payment.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (SelectedInvoice.BalanceAmount <= 0)
            {
                MessageBox.Show("This invoice is already fully paid.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Views.PaymentDialog(SelectedInvoice.BalanceAmount);
            dialog.ShowDialog();

            if (!dialog.IsSaved) return;

            decimal paymentAmount = dialog.PaymentAmount;

            if (paymentAmount <= 0)
            {
                MessageBox.Show("Please enter a valid positive amount.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (paymentAmount > SelectedInvoice.BalanceAmount)
            {
                MessageBox.Show($"Payment amount cannot exceed balance (₹{SelectedInvoice.BalanceAmount:N2}).", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SelectedInvoice.PaidAmount += paymentAmount;
                SelectedInvoice.BalanceAmount = SelectedInvoice.TotalAmount - SelectedInvoice.PaidAmount;
                await _invoiceRepository.UpdateAsync(SelectedInvoice);
                
                ApplyFilters();
                Views.ThemedMessageBox.ShowSuccess($"Payment of ₹{paymentAmount:N2} recorded on {dialog.PaymentDate:dd-MMM-yyyy} via {dialog.PaymentMode}.\nNew Balance: ₹{SelectedInvoice.BalanceAmount:N2}");
            }
            catch (Exception ex)
            {
                Views.ThemedMessageBox.ShowError($"Error recording payment: {ex.Message}");
            }

        }

    }
}

