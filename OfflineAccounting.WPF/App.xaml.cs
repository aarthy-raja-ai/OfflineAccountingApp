using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;
using OfflineAccounting.Infrastructure.Repositories;
using OfflineAccounting.Infrastructure.Security;
using OfflineAccounting.Infrastructure.Services;
using OfflineAccounting.WPF.Services;
using OfflineAccounting.WPF.ViewModels;
using System;
using System.Windows;

namespace OfflineAccounting.WPF
{
    public partial class App : System.Windows.Application
    {
        public IServiceProvider Services { get; private set; } = null!;

        public new static App Current => (App)System.Windows.Application.Current;

        public App()
        {
            // Subscribe to exceptions immediately
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            DispatcherUnhandledException += App_DispatcherUnhandledException;

            try
            {
                // Apply database migrations before DI setup
                DatabaseMigrationHelper.ApplyMigrations();
                
                Services = ConfigureServices();
            }
            catch (Exception ex)
            {
                LogException(ex, "Constructor/ConfigureServices");
                MessageBox.Show($"Critical Initialization Error: {ex.Message}\nCheck crash.log for details.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        private static IServiceProvider ConfigureServices()
        {
            var services = new ServiceCollection();

            // Infrastructure
            services.AddSingleton<ILoggingService, LoggingService>();
            services.AddSingleton<IUserContext, UserContext>();
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddSingleton<IGstService, GstService>();
            services.AddSingleton<IEncryptionService, AesEncryptionService>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddTransient<IAuditService, AuditService>();
            services.AddTransient<IExportService, ExportService>();
            services.AddTransient<IDocumentService, DocumentService>();
            services.AddTransient<IAccountingService, AccountingService>();
            services.AddTransient<IExpenseService, ExpenseService>();
            services.AddTransient<IInventoryService, InventoryService>();
            services.AddTransient<IPdfService, PdfService>();
            services.AddTransient<IGstReportService, GstReportService>();
            services.AddSingleton<IOcrService, OcrService>();
            // services.AddTransient<IPricePredictionService, PricePredictionService>();
            // services.AddSingleton<OfflineAccounting.Application.Services.IImageService, ImageService>();
            services.AddDbContext<AppDbContext>();

            // Repositories
            services.AddTransient<IUserRepository, UserRepository>();
            services.AddTransient<IRoleRepository, RoleRepository>();
            services.AddTransient<ICompanyRepository, CompanyRepository>();
            services.AddTransient<IPartyRepository, PartyRepository>();
            services.AddTransient<IItemRepository, ItemRepository>();
            services.AddTransient<IInvoiceRepository, InvoiceRepository>();
            services.AddTransient<IPaymentRepository, PaymentRepository>();
            services.AddTransient<IPurchaseRepository, PurchaseRepository>();
            services.AddTransient<IExpenseRepository, ExpenseRepository>();
            services.AddTransient<ILedgerRepository, LedgerRepository>();
            services.AddTransient<IStockAdjustmentRepository, StockAdjustmentRepository>();
            services.AddTransient<IQuotationRepository, QuotationRepository>();
            services.AddTransient<ICreditNoteRepository, CreditNoteRepository>();
            services.AddTransient<IDebitNoteRepository, DebitNoteRepository>();
            services.AddTransient<IInvoiceEditHistoryRepository, InvoiceEditHistoryRepository>();
            services.AddTransient<IExpenseCategoryRepository, ExpenseCategoryRepository>();
            services.AddTransient<IRecurringExpenseRepository, RecurringExpenseRepository>();
            services.AddTransient<IAccountingTransactionRepository, AccountingTransactionRepository>();

            // ViewModels
            services.AddTransient<MainViewModel>();
            services.AddTransient<PartyViewModel>();
            services.AddTransient<ItemViewModel>();
            services.AddTransient<InvoiceViewModel>(s => new InvoiceViewModel(
                s.GetRequiredService<IInvoiceRepository>(),
                s.GetRequiredService<IPartyRepository>(),
                s.GetRequiredService<IItemRepository>(),
                s.GetRequiredService<IPaymentRepository>(),
                s.GetRequiredService<IInvoiceEditHistoryRepository>(),
                s.GetRequiredService<IGstService>(),
                s.GetRequiredService<IDocumentService>(),
                s.GetRequiredService<IAccountingService>(),
                s.GetRequiredService<IUserContext>(),
                s.GetRequiredService<IAuditService>(),
                s.GetRequiredService<IPdfService>()));
            services.AddTransient<PaymentViewModel>();
            services.AddTransient<PurchaseViewModel>(s => new PurchaseViewModel(
                s.GetRequiredService<IPurchaseRepository>(),
                s.GetRequiredService<IPartyRepository>(),
                s.GetRequiredService<IItemRepository>(),
                s.GetRequiredService<IGstService>(),
                s.GetRequiredService<IAccountingService>(),
                s.GetRequiredService<IUserContext>(),
                s.GetRequiredService<IOcrService>()));
            services.AddTransient<DashboardViewModel>();
            services.AddTransient<ReportViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<ExpenseViewModel>();
            services.AddTransient<StockAdjustmentViewModel>();
            services.AddTransient<QuotationViewModel>();
            services.AddTransient<UserRolesViewModel>();
            services.AddTransient<CreditNoteViewModel>();
            services.AddTransient<GstReportViewModel>();
            services.AddTransient<InvoiceHistoryViewModel>();
            services.AddTransient<TransactionHistoryViewModel>();
            services.AddTransient<DebitNoteViewModel>();
            services.AddTransient<SalesReportViewModel>();
            services.AddTransient<StaffViewModel>();
            services.AddTransient<AttendanceViewModel>();
            services.AddTransient<PurchaseHistoryViewModel>();
            services.AddTransient<RecurringExpenseViewModel>();
            services.AddTransient<JournalEntryViewModel>();

            // Windows
            services.AddTransient<MainWindow>();

            return services.BuildServiceProvider();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                if (Services == null) return;

                var logger = Services.GetRequiredService<ILoggingService>();
                logger.LogInformation("Application Starting...");

                using (var scope = Services.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    context.Database.EnsureCreated();

                    // Lightweight Migration for SQLite: Add missing columns if they don't exist
                    var conn = context.Database.GetDbConnection();
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    
                    using (var cmd = conn.CreateCommand())
                    {
                        // Add missing Parties columns
                        var partyColumns = new[] { "City", "PinCode", "PAN", "State", "OpeningBalance", "CurrentBalance" };
                        foreach (var col in partyColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Parties') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = (col == "City" || col == "PinCode" || col == "PAN" || col == "State") ? "TEXT" : "NUMERIC DEFAULT 0";
                                cmd.CommandText = $"ALTER TABLE Parties ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing Invoices columns
                        var invoiceColumns = new[] 
                        { 
                            "TotalCGST", "TotalSGST", "TotalIGST", "PaidAmount", 
                            "BalanceAmount", "PaymentMode", "TotalAmount", "TotalTax" 
                        };
                        foreach (var col in invoiceColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Invoices') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = col == "PaymentMode" ? "TEXT" : "NUMERIC DEFAULT 0";
                                cmd.CommandText = $"ALTER TABLE Invoices ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing Items columns
                        var itemColumns = new[] 
                        { 
                            "Barcode", "HSNCode", "SalePrice", "PurchasePrice", 
                            "TaxRate", "StockQuantity", "MinStockLevel", "Unit" 
                        };
                        foreach (var col in itemColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Items') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = (col == "Barcode" || col == "HSNCode" || col == "Unit") ? "TEXT" : "NUMERIC DEFAULT 0";
                                cmd.CommandText = $"ALTER TABLE Items ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing InvoiceItems columns
                        var invoiceItemColumns = new[] { "CGST", "SGST", "IGST", "Total", "Rate", "Quantity", "TaxRate" };
                        foreach (var col in invoiceItemColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('InvoiceItems') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                cmd.CommandText = $"ALTER TABLE InvoiceItems ADD COLUMN {col} NUMERIC DEFAULT 0";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing Companies columns
                        var companyColumns = new[]
                        {
                            "LegalName", "PAN", "BusinessType", "State", "GstType",
                            "LogoPath", "FinancialYearStart", "InvoiceTemplate",
                            "CustomTerms", "IsRegistered"
                        };

                        foreach (var col in companyColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Companies') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = col switch
                                {
                                    "IsRegistered" => "INTEGER DEFAULT 0",
                                    "FinancialYearStart" => "TEXT",
                                    _ => "TEXT"
                                };
                                cmd.CommandText = $"ALTER TABLE Companies ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing Payments columns
                        var paymentColumns = new[] { "Type", "Mode", "Amount", "ReferenceNumber", "Remarks", "InvoiceId", "PurchaseId" };
                        foreach (var col in paymentColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Payments') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = col switch {
                                    "Amount" => "NUMERIC DEFAULT 0",
                                    "InvoiceId" => "INTEGER",
                                    "PurchaseId" => "INTEGER",
                                    _ => "TEXT"
                                };
                                cmd.CommandText = $"ALTER TABLE Payments ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing Purchases columns
                        var purchaseColumns = new[] { "TotalAmount", "TotalTax", "TotalCGST", "TotalSGST", "TotalIGST", "PaidAmount", "BalanceAmount", "PaymentMode", "ReferenceNumber" };
                        foreach (var col in purchaseColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Purchases') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = (col == "PaymentMode" || col == "ReferenceNumber") ? "TEXT" : "NUMERIC DEFAULT 0";
                                cmd.CommandText = $"ALTER TABLE Purchases ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add missing PurchaseItems columns
                        var purchaseItemColumns = new[] { "CGST", "SGST", "IGST", "Total", "TaxAmount", "TaxRate", "Rate", "Quantity" };
                        foreach (var col in purchaseItemColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('PurchaseItems') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                cmd.CommandText = $"ALTER TABLE PurchaseItems ADD COLUMN {col} NUMERIC DEFAULT 0";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add Quotations table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Quotations'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE Quotations (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                QuotationNumber TEXT NOT NULL,
                                Date TEXT NOT NULL,
                                ExpiryDate TEXT,
                                PartyId INTEGER NOT NULL,
                                CompanyId INTEGER NOT NULL,
                                SubTotal TEXT NOT NULL,
                                TaxTotal TEXT NOT NULL,
                                TotalAmount TEXT NOT NULL,
                                Status TEXT NOT NULL,
                                Notes TEXT,
                                Terms TEXT
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Add QuotationItems table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='QuotationItems'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE QuotationItems (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                QuotationId INTEGER NOT NULL,
                                ItemId INTEGER NOT NULL,
                                Description TEXT,
                                Quantity TEXT NOT NULL,
                                UnitPrice TEXT NOT NULL,
                                TaxRate TEXT NOT NULL,
                                TaxAmount TEXT NOT NULL,
                                Discount TEXT NOT NULL,
                                Total TEXT NOT NULL
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Add Expenses table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Expenses'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE Expenses (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Date TEXT NOT NULL,
                                Amount TEXT NOT NULL,
                                Description TEXT,
                                LedgerId INTEGER NOT NULL,
                                Mode TEXT NOT NULL,
                                ReferenceNumber TEXT,
                                ReceiptPath TEXT,
                                CompanyId INTEGER NOT NULL,
                                TransactionId INTEGER
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Add StockAdjustments table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='StockAdjustments'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE StockAdjustments (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Date TEXT NOT NULL,
                                ItemId INTEGER NOT NULL,
                                Quantity TEXT NOT NULL,
                                Reason TEXT NOT NULL,
                                CompanyId INTEGER NOT NULL
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Add AuditLogs table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='AuditLogs'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE AuditLogs (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Action TEXT NOT NULL,
                                EntityName TEXT,
                                EntityId TEXT,
                                Details TEXT,
                                Username TEXT,
                                Timestamp TEXT NOT NULL,
                                CompanyId INTEGER
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Add missing Roles columns (for new permission system)
                        var roleColumns = new[] { "Description", "IsSystemRole" };
                        foreach (var col in roleColumns)
                        {
                            cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Roles') WHERE name='{col}'";
                            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                            {
                                string type = col == "IsSystemRole" ? "INTEGER DEFAULT 0" : "TEXT";
                                cmd.CommandText = $"ALTER TABLE Roles ADD COLUMN {col} {type}";
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Add Permissions table if missing
                        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Permissions'";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            cmd.CommandText = @"CREATE TABLE Permissions (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                RoleId INTEGER NOT NULL,
                                Module TEXT NOT NULL,
                                CanView INTEGER NOT NULL DEFAULT 0,
                                CanCreate INTEGER NOT NULL DEFAULT 0,
                                CanEdit INTEGER NOT NULL DEFAULT 0,
                                CanDelete INTEGER NOT NULL DEFAULT 0,
                                CanExport INTEGER NOT NULL DEFAULT 0,
                                FOREIGN KEY (RoleId) REFERENCES Roles(Id) ON DELETE CASCADE
                            )";
                            cmd.ExecuteNonQuery();
                        }

                        // Seed default roles if they don't have permissions
                        var roleRepo = scope.ServiceProvider.GetRequiredService<IRoleRepository>();
                        roleRepo.SeedDefaultRolesAsync().GetAwaiter().GetResult();
                    }
                }

                var mainWindow = Services.GetRequiredService<MainWindow>();
                // DataContext is already set in MainWindow constructor via DI
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                var logger = Services?.GetService<ILoggingService>();
                logger?.LogError("Startup Error", ex);
                MessageBox.Show($"Startup Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogException(e.Exception, "DispatcherUnhandledException");
            MessageBox.Show($"An unexpected error occurred: {e.Exception.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                LogException(ex, "CurrentDomain_UnhandledException");
                MessageBox.Show($"Critical Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogException(Exception ex, string source)
        {
            try
            {
                string logFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                string message = $"[{DateTime.Now}] [{source}] {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}--------------------------------{Environment.NewLine}";
                System.IO.File.AppendAllText(logFile, message);
            }
            catch
            {
                // Verify log failure is ignored to avoid loop
            }
        }
        protected override async void OnExit(ExitEventArgs e)
        {
            var backupService = Services?.GetService<IBackupService>();
            if (backupService != null && backupService.IsAutoBackupEnabled())
            {
                await backupService.CreateBackupAsync();
            }
            
            base.OnExit(e);
        }
    }
}
