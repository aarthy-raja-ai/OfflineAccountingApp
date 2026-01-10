using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class DashboardViewModel : ObservableObject, IDisposable
    {
        private readonly AppDbContext _context;
        private readonly IUserContext _userContext;
        private readonly Action<string> _navigate;

        // Summary Stats
        [ObservableProperty]
        private decimal _totalSales;

        [ObservableProperty]
        private decimal _cashBankBalance;

        [ObservableProperty]
        private decimal _totalReceivables;

        [ObservableProperty]
        private decimal _totalPayables;

        // New Vital Stats
        [ObservableProperty]
        private decimal _amountReceived;

        [ObservableProperty]
        private decimal _amountPaid;

        [ObservableProperty]
        private decimal _amountOutstanding;

        [ObservableProperty]
        private int _unpaidInvoicesCount;

        [ObservableProperty]
        private int _overdueInvoicesCount;

        [ObservableProperty]
        private int _openQuotationsCount;

        [ObservableProperty]
        private int _unpaidPurchasesCount;

        // Company Info
        [ObservableProperty]
        private string _companyName = string.Empty;

        [ObservableProperty]
        private string _loggedUserName = string.Empty;

        [ObservableProperty]
        private bool _isAdmin;

        [ObservableProperty]
        private string _currentDate = DateTime.Now.ToString("dddd, MMMM dd, yyyy");

        [ObservableProperty]
        private string _currentTime = DateTime.Now.ToString("HH:mm:ss");

        [ObservableProperty]
        private ObservableCollection<Item> _lowStockItems = new();

        [ObservableProperty]
        private ObservableCollection<SalesTrendPoint> _salesTrend = new();

        // Recent Activity
        [ObservableProperty]
        private ObservableCollection<RecentActivityItem> _recentActivities = new();

        public DashboardViewModel(AppDbContext context, IUserContext userContext, Action<string> navigate)
        {
            _context = context;
            _userContext = userContext;
            _navigate = navigate;
            CompanyName = _userContext.ActiveCompany?.Name ?? "No Active Company";
            LoggedUserName = _userContext.CurrentUser?.Username ?? "Guest";
            IsAdmin = _userContext.CurrentUser?.Role?.Name?.Equals("Admin", StringComparison.OrdinalIgnoreCase) == true;
            
            // Subscribe to company change events for auto-refresh
            _userContext.ActiveCompanyChanged += OnActiveCompanyChanged;
            
            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            try
            {
                await LoadDashboardData();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Dashboard initialization error: {ex.Message}");
            }
        }

        private void OnActiveCompanyChanged()
        {
            CompanyName = _userContext.ActiveCompany?.Name ?? "No Active Company";
            InitializeAsync();
        }

        // Navigation Commands
        [RelayCommand]
        public void NavigateToInvoice() => _navigate?.Invoke("Invoice");

        [RelayCommand]
        public void NavigateToPurchase() => _navigate?.Invoke("Purchase");

        [RelayCommand]
        public void NavigateToPayment() => _navigate?.Invoke("Payment");

        [RelayCommand]
        public void NavigateToParty() => _navigate?.Invoke("Party");

        [RelayCommand]
        public void NavigateToSettings() => _navigate?.Invoke("Settings");

        [RelayCommand]
        public void NavigateToQuotation() => _navigate?.Invoke("Quotation");

        [RelayCommand]
        public void NavigateToExpense() => _navigate?.Invoke("Expense");

        [RelayCommand]
        public void NavigateToItems() => _navigate?.Invoke("Items");

        [RelayCommand]
        public void NavigateToInvoiceHistory() => _navigate?.Invoke("InvoiceHistory");

        [RelayCommand]
        public void NavigateToPurchaseHistory() => _navigate?.Invoke("PurchaseHistory");

        [RelayCommand]
        public void NavigateToQuotations() => _navigate?.Invoke("Quotation");

        [RelayCommand]
        public void Logout() => _navigate?.Invoke("Logout");

        [RelayCommand]
        public void NavigateToPaymentIn() => _navigate?.Invoke("Payment");

        [RelayCommand]
        public void NavigateToPaymentOut() => _navigate?.Invoke("Payment");

        [RelayCommand]
        public async Task LoadDashboardData()
        {
            if (_userContext.ActiveCompany == null) return;

            try
            {
                var companyId = _userContext.ActiveCompany.Id;
                var today = DateTime.Today;
                var thirtyDaysAgo = today.AddDays(-30);

                // 1. Total Sales (Income Group)
                TotalSales = await _context.Invoices
                    .Where(i => i.CompanyId == companyId)
                    .SumAsync(i => i.TotalAmount);

                // 2. Cash & Bank Balance
                var cashLedger = await _context.Ledgers
                    .Where(l => (l.Name == "Cash" || l.Name == "Bank") && l.CompanyId == companyId)
                    .ToListAsync();
                
                var ledgerIds = cashLedger.Select(l => l.Id).ToList();
                var entries = await _context.JournalEntries
                    .Where(j => ledgerIds.Contains(j.LedgerId))
                    .ToListAsync();
                
                CashBankBalance = entries.Sum(e => e.IsDebit ? e.Amount : -e.Amount);

                // 3. Receivables (Customers)
                var customerLedgers = await _context.Ledgers
                    .Where(l => l.Group == "Asset" && l.Name.Contains("(Customer)") && l.CompanyId == companyId)
                    .Select(l => l.Id)
                    .ToListAsync();
                
                var customerEntries = await _context.JournalEntries
                    .Where(j => customerLedgers.Contains(j.LedgerId))
                    .ToListAsync();
                
                TotalReceivables = customerEntries.Sum(e => e.IsDebit ? e.Amount : -e.Amount);

                // 4. Payables (Vendors)
                var vendorLedgers = await _context.Ledgers
                    .Where(l => l.Group == "Liability" && l.Name.Contains("(Vendor)") && l.CompanyId == companyId)
                    .Select(l => l.Id)
                    .ToListAsync();

                var vendorEntries = await _context.JournalEntries
                    .Where(j => vendorLedgers.Contains(j.LedgerId))
                    .ToListAsync();

                TotalPayables = vendorEntries.Sum(e => e.IsDebit ? -e.Amount : e.Amount);

                // 5. Amount Received & Paid (Last 30 days)
                AmountReceived = await _context.Invoices
                    .Where(i => i.CompanyId == companyId && i.Date >= thirtyDaysAgo)
                    .SumAsync(i => i.PaidAmount);

                AmountPaid = await _context.Purchases
                    .Where(p => p.CompanyId == companyId && p.Date >= thirtyDaysAgo)
                    .SumAsync(p => p.PaidAmount);

                // 6. Vital Stats - Outstanding Amount (sum of unpaid invoice balances)
                AmountOutstanding = await _context.Invoices
                    .Where(i => i.CompanyId == companyId)
                    .SumAsync(i => i.BalanceAmount);

                // 7. Unpaid Invoices Count
                UnpaidInvoicesCount = await _context.Invoices
                    .Where(i => i.CompanyId == companyId && i.BalanceAmount > 0)
                    .CountAsync();

                // 8. Overdue Invoices Count (more than 30 days old with balance)
                OverdueInvoicesCount = await _context.Invoices
                    .Where(i => i.CompanyId == companyId && i.BalanceAmount > 0 && i.Date < thirtyDaysAgo)
                    .CountAsync();

                // 9. Open Quotations Count
                OpenQuotationsCount = await _context.Quotations
                    .Where(q => q.CompanyId == companyId) // Temporarily removed Status filter
                    .CountAsync();

                // 10. Unpaid Purchases Count
                UnpaidPurchasesCount = await _context.Purchases
                    .Where(p => p.CompanyId == companyId && p.BalanceAmount > 0)
                    .CountAsync();

                // 11. Low Stock Alerts
                var lowStock = await _context.Items
                    .Where(i => i.StockQuantity <= i.MinStockLevel && i.CompanyId == companyId)
                    .Take(5)
                    .ToListAsync();
                
                LowStockItems.Clear();
                foreach (var item in lowStock)
                {
                    LowStockItems.Add(item);
                }

                // 12. Sales Trend (Last 5 Months)
                var months = Enumerable.Range(0, 5).Reverse();
                SalesTrend.Clear();
                foreach (var m in months)
                {
                    var targetMonth = today.AddMonths(-m);
                    var startOfMonth = new DateTime(targetMonth.Year, targetMonth.Month, 1);
                    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                    var monthlySales = await _context.Invoices
                        .Where(i => i.CompanyId == companyId && i.Date >= startOfMonth && i.Date <= endOfMonth)
                        .SumAsync(i => i.TotalAmount);

                    SalesTrend.Add(new SalesTrendPoint 
                    { 
                        MonthName = targetMonth.ToString("MMM"), 
                        Amount = (double)monthlySales,
                        // Visual height mapping (max height 150)
                        PercentageHeight = monthlySales > 0 ? Math.Min(150, (double)monthlySales / 1000) : 10 // Placeholder logic for scaling
                    });
                }

                // 13. Recent Activities
                var recentSales = await _context.Invoices
                    .Where(i => i.CompanyId == companyId)
                    .OrderByDescending(i => i.Date)
                    .Take(5)
                    .Select(i => new RecentActivityItem
                    {
                        Type = "Sale",
                        Description = $"Invoice #{i.InvoiceNumber}",
                        Amount = i.TotalAmount,
                        Date = i.Date,
                        PartyName = i.Party.Name
                    })
                    .ToListAsync();

                var recentPurchases = await _context.Purchases
                    .Where(p => p.CompanyId == companyId)
                    .OrderByDescending(p => p.Date)
                    .Take(5)
                    .Select(p => new RecentActivityItem
                    {
                        Type = "Purchase",
                        Description = $"Purchase #{p.PurchaseNumber}",
                        Amount = p.TotalAmount,
                        Date = p.Date,
                        PartyName = p.Party.Name
                    })
                    .ToListAsync();

                RecentActivities.Clear();
                var combined = recentSales.Concat(recentPurchases)
                    .OrderByDescending(a => a.Date)
                    .Take(8);
                
                foreach (var activity in combined)
                {
                    RecentActivities.Add(activity);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Dashboard Load Error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _userContext.ActiveCompanyChanged -= OnActiveCompanyChanged;
        }
    }

    // Helper class for recent activity
    public class RecentActivityItem
    {
        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string PartyName { get; set; } = string.Empty;
        public string Icon => Type == "Sale" ? "\uE136" : "\uED15";
        public string Color => Type == "Sale" ? "#22c55e" : "#ef4444";
    }

    public class SalesTrendPoint
    {
        public string MonthName { get; set; } = string.Empty;
        public double Amount { get; set; }
        public double PercentageHeight { get; set; }
    }
}
