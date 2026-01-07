using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        private readonly IUserContext _userContext;

        public AppDbContext(DbContextOptions<AppDbContext> options, IUserContext userContext) : base(options)
        {
            _userContext = userContext;
        }

        public AppDbContext(IUserContext userContext)
        {
            _userContext = userContext;
        }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Party> Parties { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseItem> PurchaseItems { get; set; }
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        public DbSet<Ledger> Ledgers { get; set; } = null!;
        public DbSet<AccountingTransaction> AccountingTransactions { get; set; } = null!;
        public DbSet<JournalEntry> JournalEntries { get; set; } = null!;
        public DbSet<Expense> Expenses { get; set; } = null!;
        public DbSet<StockAdjustment> StockAdjustments { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<Quotation> Quotations { get; set; } = null!;
        public DbSet<QuotationItem> QuotationItems { get; set; } = null!;
        public DbSet<Permission> Permissions { get; set; } = null!;
        public DbSet<CreditNote> CreditNotes { get; set; } = null!;
        public DbSet<CreditNoteItem> CreditNoteItems { get; set; } = null!;
        public DbSet<DebitNote> DebitNotes { get; set; } = null!;
        public DbSet<DebitNoteItem> DebitNoteItems { get; set; } = null!;
        public DbSet<Staff> Staff { get; set; } = null!;
        public DbSet<Attendance> Attendances { get; set; } = null!;
        public DbSet<ExpenseCategory> ExpenseCategories { get; set; } = null!;
        public DbSet<RecurringExpense> RecurringExpenses { get; set; } = null!;
        public DbSet<InvoiceEditHistory> InvoiceEditHistories { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Party>()
                .Property(p => p.GSTIN)
                .IsRequired(false);

            modelBuilder.Entity<Company>()
                .Property(c => c.GSTIN)
                .IsRequired(false);

            // Role-User Relationship
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId);

            // User-Company many-to-many relationship
            modelBuilder.Entity<User>()
                .HasMany(u => u.Companies)
                .WithMany(c => c.Users)
                .UsingEntity(j => j.ToTable("UserCompanies"));

            // Role-Permission relationship
            modelBuilder.Entity<Permission>()
                .HasOne(p => p.Role)
                .WithMany(r => r.Permissions)
                .HasForeignKey(p => p.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Multi-company relationships
            modelBuilder.Entity<Party>()
                .HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId);

            modelBuilder.Entity<Item>()
                .HasOne(i => i.Company)
                .WithMany()
                .HasForeignKey(i => i.CompanyId);

            modelBuilder.Entity<Invoice>()
                .HasOne(i => i.Company)
                .WithMany()
                .HasForeignKey(i => i.CompanyId);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId);

            modelBuilder.Entity<Purchase>()
                .HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId);

            modelBuilder.Entity<Ledger>()
                .HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId);

            modelBuilder.Entity<AccountingTransaction>()
                .HasOne(t => t.Company)
                .WithMany()
                .HasForeignKey(t => t.CompanyId);

            modelBuilder.Entity<JournalEntry>()
                .HasOne(j => j.Transaction)
                .WithMany(t => t.JournalEntries)
                .HasForeignKey(j => j.TransactionId);

            modelBuilder.Entity<JournalEntry>()
                .HasOne(j => j.Ledger)
                .WithMany(l => l.JournalEntries)
                .HasForeignKey(j => j.LedgerId);

            modelBuilder.Entity<Expense>()
                .HasOne(e => e.Company)
                .WithMany()
                .HasForeignKey(e => e.CompanyId);

            modelBuilder.Entity<Expense>()
                .HasOne(e => e.Ledger)
                .WithMany()
                .HasForeignKey(e => e.LedgerId);

            modelBuilder.Entity<StockAdjustment>()
                .HasOne(s => s.Company)
                .WithMany()
                .HasForeignKey(s => s.CompanyId);

            modelBuilder.Entity<StockAdjustment>()
                .HasOne(s => s.Item)
                .WithMany()
                .HasForeignKey(s => s.ItemId);

            // Global Query Filters for Company Isolation
            modelBuilder.Entity<Party>().HasQueryFilter(p => p.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Item>().HasQueryFilter(i => i.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Invoice>().HasQueryFilter(i => i.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Payment>().HasQueryFilter(p => p.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Purchase>().HasQueryFilter(p => p.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Ledger>().HasQueryFilter(l => l.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<AccountingTransaction>().HasQueryFilter(t => t.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Expense>().HasQueryFilter(e => e.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<StockAdjustment>().HasQueryFilter(s => s.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
            modelBuilder.Entity<Quotation>().HasQueryFilter(q => q.CompanyId == (_userContext.ActiveCompany != null ? _userContext.ActiveCompany.Id : -1));
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite("Data Source=OfflineAccounting.db");
            }
        }
    }
}
