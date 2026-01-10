using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;

namespace OfflineAccounting.WPF.ViewModels
{
    public class LedgerItem
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Debit { get; set; } = string.Empty;
        public string Credit { get; set; } = string.Empty;
        public decimal Balance { get; set; }
    }

    public class TrialBalanceItem
    {
        public string LedgerName { get; set; } = string.Empty;
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance => Debit - Credit;
    }

    public class PLItem
    {
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsNegative { get; set; }
    }

    public class GstReportItem
    {
        public decimal TaxRate { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal Igst { get; set; }
        public decimal Cgst { get; set; }
        public decimal Sgst { get; set; }
        public decimal TotalTax => Igst + Cgst + Sgst;
    }

    public partial class ReportViewModel : ObservableObject
    {
        private readonly IPartyRepository _partyRepository;
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPaymentRepository _paymentRepository;

        [ObservableProperty]
        private ObservableCollection<Party> _parties = new();

        [ObservableProperty]
        private Party? _selectedParty;

        [ObservableProperty]
        private DateTime _fromDate;

        [ObservableProperty]
        private DateTime _toDate;

        [ObservableProperty]
        private ObservableCollection<LedgerItem> _ledgerItems = new();

        [ObservableProperty]
        private decimal _closingBalance;

        [ObservableProperty]
        private ObservableCollection<TrialBalanceItem> _trialBalanceItems = new();

        [ObservableProperty]
        private decimal _totalDebit;

        [ObservableProperty]
        private decimal _totalCredit;

        // P&L Properties
        [ObservableProperty] private ObservableCollection<PLItem> _revenueItems = new();
        [ObservableProperty] private ObservableCollection<PLItem> _expenseItems = new();
        [ObservableProperty] private decimal _totalRevenue;
        [ObservableProperty] private decimal _totalExpenses;
        [ObservableProperty] private decimal _netProfit;

        // Balance Sheet Properties
        [ObservableProperty] private ObservableCollection<PLItem> _assetItems = new();
        [ObservableProperty] private ObservableCollection<PLItem> _liabilityItems = new();
        [ObservableProperty] private decimal _totalAssets;
        [ObservableProperty] private decimal _totalLiabilities;

        // GST Report Properties
        [ObservableProperty] private ObservableCollection<GstReportItem> _gstr1Items = new();
        [ObservableProperty] private ObservableCollection<GstReportItem> _itcItems = new(); // For GSTR-3B

        private readonly OfflineAccounting.Infrastructure.Data.AppDbContext _context;
        private readonly IExportService _exportService;

        public ReportViewModel(
            IPartyRepository partyRepository, 
            IInvoiceRepository invoiceRepository, 
            IPaymentRepository paymentRepository,
            OfflineAccounting.Infrastructure.Data.AppDbContext context,
            IExportService exportService)
        {
            _partyRepository = partyRepository;
            _invoiceRepository = invoiceRepository;
            _paymentRepository = paymentRepository;
            _context = context;
            _exportService = exportService;

            FromDate = DateTime.Now.AddDays(-30);
            ToDate = DateTime.Now;

            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            try
            {
                await LoadPartiesAsync();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to load parties: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            }
        }

        private async Task LoadPartiesAsync()
        {
            var p = await _partyRepository.GetAllAsync();
            Parties = new ObservableCollection<Party>(p);
        }

        [RelayCommand]
        public async Task GenerateLedgerAsync()
        {
            if (SelectedParty == null) return;

            LedgerItems.Clear();

            // Fetch Invoices
            // Note: In real app, we should filter by Date in Repository. Fetching all for demo.
            var allInvoices = await _invoiceRepository.FindAsync(x => x.PartyId == SelectedParty.Id); 
            var filteredInvoices = allInvoices.Where(x => x.Date >= FromDate && x.Date <= ToDate).ToList();

            // Fetch Payments
            var allPayments = await _paymentRepository.GetPaymentsByPartyAsync(SelectedParty.Id);
            var filteredPayments = allPayments.Where(x => x.Date >= FromDate && x.Date <= ToDate).ToList();

            // Merge
            var items = new List<LedgerItem>();

            foreach(var inv in filteredInvoices)
            {
                items.Add(new LedgerItem
                {
                    Date = inv.Date,
                    Type = "Invoice",
                    Reference = inv.InvoiceNumber ?? string.Empty,
                    Debit = inv.TotalAmount.ToString("F2"),
                    Credit = "",
                    Balance = 0 // Calc later
                });
            }

            foreach(var pay in filteredPayments)
            {
                // Receipt = Credit (Money In). Payment = Debit (Money Out).
                // Actually:
                // If Customer pays us (Receipt): Credit.
                // If We pay Vendor (Payment): Debit.
                
                // Let's assume Customer View:
                // Invoice (Sales) = Debit (They owe us).
                // Receipt (Payment) = Credit (They paid us).
                
                if (pay.Type == Constants.PaymentTypes.Receipt)
                {
                    items.Add(new LedgerItem
                    {
                        Date = pay.Date,
                        Type = Constants.PaymentTypes.Receipt,
                        Reference = pay.Mode ?? string.Empty,
                        Debit = "",
                        Credit = pay.Amount.ToString("F2")
                    });
                }
                else // Payment made to Vendor
                {
                    items.Add(new LedgerItem
                    {
                        Date = pay.Date,
                        Type = "Payment",
                        Reference = pay.Mode ?? string.Empty,
                        Debit = pay.Amount.ToString("F2"),
                        Credit = ""
                    });
                }
            }

            // Sort
            items = items.OrderBy(x => x.Date).ToList();

            // Calc Running Balance
            decimal runningBal = 0; // Should ideally start with Opening Balance before FromDate
            
            // TODO: Get Opening Balance logic
            // runningBal = SelectedParty.OpeningBalance; 

            foreach(var item in items)
            {
                decimal dr = string.IsNullOrEmpty(item.Debit) ? 0 : decimal.Parse(item.Debit);
                decimal cr = string.IsNullOrEmpty(item.Credit) ? 0 : decimal.Parse(item.Credit);
                
                // Debit increases balance (Receivable), Credit decreases it.
                runningBal = runningBal + dr - cr;
                item.Balance = runningBal;
                
                LedgerItems.Add(item);
            }

            ClosingBalance = runningBal;
        }

        [RelayCommand]
        public async Task GenerateTrialBalanceAsync()
        {
            TrialBalanceItems.Clear();
            var ledgers = await _context.Ledgers.Include(l => l.JournalEntries).ToListAsync();
            
            foreach (var ledger in ledgers)
            {
                var debit = ledger.JournalEntries.Where(j => j.IsDebit).Sum(j => j.Amount);
                var credit = ledger.JournalEntries.Where(j => !j.IsDebit).Sum(j => j.Amount);
                
                if (debit != 0 || credit != 0)
                {
                    TrialBalanceItems.Add(new TrialBalanceItem
                    {
                        LedgerName = ledger.Name,
                        Debit = debit,
                        Credit = credit
                    });
                }
            }
            
            TotalDebit = TrialBalanceItems.Sum(x => x.Debit);
            TotalCredit = TrialBalanceItems.Sum(x => x.Credit);
        }

        [RelayCommand]
        public async Task GeneratePLAsync()
        {
            RevenueItems.Clear();
            ExpenseItems.Clear();

            var ledgers = await _context.Ledgers
                .Include(l => l.Group)
                .Include(l => l.JournalEntries)
                .ToListAsync();

            // 1. Revenue (Sales)
            var salesLedgers = ledgers.Where(l => l.Group == "Income" || l.Group == "Revenue" || l.Name.Contains("Sales"));
            foreach (var l in salesLedgers)
            {
                var balance = l.JournalEntries.Where(j => !j.IsDebit).Sum(j => j.Amount) - l.JournalEntries.Where(j => j.IsDebit).Sum(j => j.Amount);
                if (balance != 0) RevenueItems.Add(new PLItem { Title = l.Name, Amount = balance });
            }

            // 2. Expenses
            var expenseLedgers = ledgers.Where(l => l.Group == "Expense");
            foreach (var l in expenseLedgers)
            {
                var balance = l.JournalEntries.Where(j => j.IsDebit).Sum(j => j.Amount) - l.JournalEntries.Where(j => !j.IsDebit).Sum(j => j.Amount);
                if (balance != 0) ExpenseItems.Add(new PLItem { Title = l.Name, Amount = balance });
            }

            TotalRevenue = RevenueItems.Sum(x => x.Amount);
            TotalExpenses = ExpenseItems.Sum(x => x.Amount);
            NetProfit = TotalRevenue - TotalExpenses;
        }

        [RelayCommand]
        public async Task GenerateBalanceSheetAsync()
        {
            AssetItems.Clear();
            LiabilityItems.Clear();

            var ledgers = await _context.Ledgers.Include(l => l.JournalEntries).ToListAsync();
            
            // Assets
            var assets = ledgers.Where(l => l.Group == "Asset");
            foreach (var l in assets)
            {
                var bal = l.JournalEntries.Where(j => j.IsDebit).Sum(j => j.Amount) - l.JournalEntries.Where(j => !j.IsDebit).Sum(j => j.Amount);
                if (bal != 0) AssetItems.Add(new PLItem { Title = l.Name, Amount = bal });
            }

            // Liabilities
            var liabilities = ledgers.Where(l => l.Group == "Liability");
            foreach (var l in liabilities)
            {
                var bal = l.JournalEntries.Where(j => !j.IsDebit).Sum(j => j.Amount) - l.JournalEntries.Where(j => j.IsDebit).Sum(j => j.Amount);
                if (bal != 0) LiabilityItems.Add(new PLItem { Title = l.Name, Amount = bal });
            }

            // Add Net Profit to Liabilities (or Equity)
            await GeneratePLAsync();
            LiabilityItems.Add(new PLItem { Title = "Retained Earnings / Profit", Amount = NetProfit });

            TotalAssets = AssetItems.Sum(x => x.Amount);
            TotalLiabilities = LiabilityItems.Sum(x => x.Amount);
        }

        [RelayCommand]
        public async Task GenerateGstReportsAsync()
        {
            Gstr1Items.Clear();
            ItcItems.Clear();

            // GSTR-1 (Sales)
            var invoices = await _context.Invoices
                .Include(i => i.Items)
                .Where(i => i.Date >= FromDate && i.Date <= ToDate)
                .ToListAsync();

            var gstr1Grouped = invoices.SelectMany(i => i.Items)
                .GroupBy(it => it.TaxRate)
                .Select(g => new GstReportItem
                {
                    TaxRate = g.Key,
                    TaxableAmount = g.Sum(x => x.Quantity * x.Rate),
                    Igst = g.Sum(x => x.IGST),
                    Cgst = g.Sum(x => x.CGST),
                    Sgst = g.Sum(x => x.SGST)
                });

            foreach (var item in gstr1Grouped) Gstr1Items.Add(item);

            // ITC (Purchases)
            var purchases = await _context.Purchases
                .Include(p => p.Items)
                .Where(p => p.Date >= FromDate && p.Date <= ToDate)
                .ToListAsync();

            var itcGrouped = purchases.SelectMany(p => p.Items)
                .GroupBy(it => it.TaxRate)
                .Select(g => new GstReportItem
                {
                    TaxRate = g.Key,
                    TaxableAmount = g.Sum(x => x.Quantity * x.Rate),
                    Igst = g.Sum(x => x.IGST),
                    Cgst = g.Sum(x => x.CGST),
                    Sgst = g.Sum(x => x.SGST)
                });

            foreach (var item in itcGrouped) ItcItems.Add(item);
        }

        [RelayCommand]
        public async Task ExportLedgerAsync()
        {
            if (LedgerItems == null || !LedgerItems.Any()) return;
            string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"Ledger_{SelectedParty?.Name}_{DateTime.Now:yyyyMMdd}.csv");
            await _exportService.ExportToCsvAsync(LedgerItems, path);
            System.Windows.MessageBox.Show($"Ledger exported to: {path}");
        }

        [RelayCommand]
        public async Task ExportTrialBalanceAsync()
        {
            if (TrialBalanceItems == null || !TrialBalanceItems.Any()) return;
            string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"TrialBalance_{DateTime.Now:yyyyMMdd}.csv");
            await _exportService.ExportToCsvAsync(TrialBalanceItems, path);
            System.Windows.MessageBox.Show($"Trial Balance exported to: {path}");
        }

        [RelayCommand]
        public async Task ExportGstAsync()
        {
            if (Gstr1Items == null || !Gstr1Items.Any()) return;
            string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"GSTR1_{DateTime.Now:yyyyMMdd}.csv");
            await _exportService.ExportToCsvAsync(Gstr1Items, path);
            System.Windows.MessageBox.Show($"GSTR-1 exported to: {path}");
        }
    }
}
