using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.DTOs;
using OfflineAccounting.Application.Interfaces.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class GstReportViewModel : ObservableObject
    {
        private readonly IGstReportService _gstReportService;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private DateTime _fromDate;

        [ObservableProperty]
        private DateTime _toDate;

        [ObservableProperty]
        private Gstr1Report? _gstr1Report;

        [ObservableProperty]
        private Gstr3BReport? _gstr3BReport;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _selectedReportType = "GSTR-1";

        [ObservableProperty]
        private bool _isGstr1Selected = true;

        [ObservableProperty]
        private bool _isGstr3BSelected;

        public GstReportViewModel(IGstReportService gstReportService, IUserContext userContext)
        {
            _gstReportService = gstReportService;
            _userContext = userContext;

            // Default to current month
            var today = DateTime.Today;
            FromDate = new DateTime(today.Year, today.Month, 1);
            ToDate = today;
        }

        partial void OnSelectedReportTypeChanged(string value)
        {
            IsGstr1Selected = value == "GSTR-1";
            IsGstr3BSelected = value == "GSTR-3B";
        }

        [RelayCommand]
        public async Task GenerateReportAsync()
        {
            if (_userContext.ActiveCompany == null)
            {
                MessageBox.Show("Please select an active company.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;

            try
            {
                if (IsGstr1Selected)
                {
                    Gstr1Report = await _gstReportService.GenerateGstr1Async(FromDate, ToDate, _userContext.ActiveCompany.Id);
                    MessageBox.Show($"GSTR-1 report generated!\n\nTotal Invoices: {Gstr1Report.TotalInvoices}\nTotal Taxable: ₹{Gstr1Report.TotalTaxableValue:N2}\nTotal Tax: ₹{Gstr1Report.TotalTax:N2}",
                        "Report Generated", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    Gstr3BReport = await _gstReportService.GenerateGstr3BAsync(FromDate, ToDate, _userContext.ActiveCompany.Id);
                    MessageBox.Show($"GSTR-3B report generated!\n\nOutput Tax: ₹{(Gstr3BReport.OutwardCGST + Gstr3BReport.OutwardSGST + Gstr3BReport.OutwardIGST):N2}\nInput Tax Credit: ₹{(Gstr3BReport.ITCCGST + Gstr3BReport.ITCSGST + Gstr3BReport.ITCIGST):N2}\nNet Tax Payable: ₹{Gstr3BReport.TotalTaxPayable:N2}",
                        "Report Generated", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public async Task ExportToExcelAsync()
        {
            if (IsGstr1Selected && Gstr1Report == null || IsGstr3BSelected && Gstr3BReport == null)
            {
                MessageBox.Show("Please generate the report first.", "Export", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var fileName = IsGstr1Selected 
                    ? $"GSTR1_{FromDate:yyyyMM}_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                    : $"GSTR3B_{FromDate:yyyyMM}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                
                var outputPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Ledgerly", "GSTReports", fileName);

                string filePath;
                if (IsGstr1Selected)
                {
                    filePath = await _gstReportService.ExportGstr1ToExcelAsync(Gstr1Report!, outputPath);
                }
                else
                {
                    filePath = await _gstReportService.ExportGstr3BToExcelAsync(Gstr3BReport!, outputPath);
                }

                var result = MessageBox.Show($"Report exported to:\n{filePath}\n\nWould you like to open it?",
                    "Export Complete", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task ExportToJsonAsync()
        {
            if (Gstr1Report == null)
            {
                MessageBox.Show("Please generate GSTR-1 report first.", "Export", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var fileName = $"GSTR1_{FromDate:yyyyMM}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                var outputPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Ledgerly", "GSTReports", fileName);

                var filePath = await _gstReportService.ExportGstr1ToJsonAsync(Gstr1Report, outputPath);

                var result = MessageBox.Show($"JSON exported to:\n{filePath}\n\nThis file can be uploaded to the GST portal.\n\nWould you like to open the folder?",
                    "Export Complete", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = Path.GetDirectoryName(filePath), UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting JSON: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public void SelectQuarter(string quarter)
        {
            var year = DateTime.Today.Year;
            switch (quarter)
            {
                case "Q1":
                    FromDate = new DateTime(year, 4, 1);
                    ToDate = new DateTime(year, 6, 30);
                    break;
                case "Q2":
                    FromDate = new DateTime(year, 7, 1);
                    ToDate = new DateTime(year, 9, 30);
                    break;
                case "Q3":
                    FromDate = new DateTime(year, 10, 1);
                    ToDate = new DateTime(year, 12, 31);
                    break;
                case "Q4":
                    FromDate = new DateTime(year, 1, 1);
                    ToDate = new DateTime(year, 3, 31);
                    break;
            }
        }
    }
}
