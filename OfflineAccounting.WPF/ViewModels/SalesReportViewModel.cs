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
    public partial class SalesReportViewModel : ObservableObject
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IPartyRepository _partyRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private DateTime _fromDate = DateTime.Today.AddDays(-30);

        [ObservableProperty]
        private DateTime _toDate = DateTime.Today;

        [ObservableProperty]
        private ObservableCollection<Invoice> _invoices = new();

        [ObservableProperty]
        private bool _isLoading;

        // Summary Properties
        [ObservableProperty]
        private decimal _totalSales;

        [ObservableProperty]
        private decimal _totalTax;

        [ObservableProperty]
        private decimal _totalReceived;

        [ObservableProperty]
        private decimal _totalPending;

        [ObservableProperty]
        private int _invoiceCount;

        // Top Products
        [ObservableProperty]
        private ObservableCollection<TopProductItem> _topProducts = new();

        // Top Customers
        [ObservableProperty]
        private ObservableCollection<TopCustomerItem> _topCustomers = new();

        // Daily Sales for chart
        [ObservableProperty]
        private ObservableCollection<DailySalesItem> _dailySales = new();

        public SalesReportViewModel(
            IInvoiceRepository invoiceRepository,
            IPartyRepository partyRepository,
            IUserContext userContext)
        {
            _invoiceRepository = invoiceRepository;
            _partyRepository = partyRepository;
            _userContext = userContext;

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await GenerateReportAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        [RelayCommand]
        public async Task GenerateReportAsync()
        {
            IsLoading = true;
            try
            {
                var allInvoices = await _invoiceRepository.GetAllAsync();
                var filteredInvoices = allInvoices
                    .Where(i => i.Date >= FromDate && i.Date <= ToDate.AddDays(1))
                    .OrderByDescending(i => i.Date)
                    .ToList();

                Invoices = new ObservableCollection<Invoice>(filteredInvoices);

                // Calculate summaries
                TotalSales = filteredInvoices.Sum(i => i.TotalAmount);
                TotalTax = filteredInvoices.Sum(i => i.TotalTax);
                TotalReceived = filteredInvoices.Sum(i => i.PaidAmount);
                TotalPending = filteredInvoices.Sum(i => i.BalanceAmount);
                InvoiceCount = filteredInvoices.Count;

                // Top Products (aggregate from invoice items)
                var productSales = filteredInvoices
                    .Where(i => i.Items != null)
                    .SelectMany(i => i.Items)
                    .GroupBy(item => item.ItemName)
                    .Select(g => new TopProductItem
                    {
                        ProductName = g.Key ?? "Unknown",
                        Quantity = g.Sum(x => x.Quantity),
                        TotalSales = g.Sum(x => x.Total)
                    })
                    .OrderByDescending(x => x.TotalSales)
                    .Take(5)
                    .ToList();
                TopProducts = new ObservableCollection<TopProductItem>(productSales);

                // Top Customers
                var customerSales = filteredInvoices
                    .GroupBy(i => i.PartyId)
                    .Select(g => new TopCustomerItem
                    {
                        CustomerName = g.First().Party?.Name ?? "Unknown",
                        InvoiceCount = g.Count(),
                        TotalSales = g.Sum(x => x.TotalAmount)
                    })
                    .OrderByDescending(x => x.TotalSales)
                    .Take(5)
                    .ToList();
                TopCustomers = new ObservableCollection<TopCustomerItem>(customerSales);

                // Daily Sales
                var daily = filteredInvoices
                    .GroupBy(i => i.Date.Date)
                    .Select(g => new DailySalesItem
                    {
                        Date = g.Key,
                        TotalSales = g.Sum(x => x.TotalAmount),
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Date)
                    .ToList();
                DailySales = new ObservableCollection<DailySalesItem>(daily);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public void SetDateRange(string range)
        {
            var today = DateTime.Today;
            switch (range)
            {
                case "Today":
                    FromDate = today;
                    ToDate = today;
                    break;
                case "Week":
                    FromDate = today.AddDays(-7);
                    ToDate = today;
                    break;
                case "Month":
                    FromDate = new DateTime(today.Year, today.Month, 1);
                    ToDate = today;
                    break;
                case "Quarter":
                    FromDate = today.AddMonths(-3);
                    ToDate = today;
                    break;
                case "Year":
                    FromDate = new DateTime(today.Year, 1, 1);
                    ToDate = today;
                    break;
            }
            _ = GenerateReportAsync();
        }
    }

    // Helper classes
    public class TopProductItem
    {
        public string ProductName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal TotalSales { get; set; }
    }

    public class TopCustomerItem
    {
        public string CustomerName { get; set; } = string.Empty;
        public int InvoiceCount { get; set; }
        public decimal TotalSales { get; set; }
    }

    public class DailySalesItem
    {
        public DateTime Date { get; set; }
        public decimal TotalSales { get; set; }
        public int Count { get; set; }
    }
}
