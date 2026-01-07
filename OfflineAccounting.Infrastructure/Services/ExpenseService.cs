using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly AppDbContext _context;
        private readonly IAccountingService _accountingService;
        private readonly string _receiptsFolder;

        public ExpenseService(AppDbContext context, IAccountingService accountingService)
        {
            _context = context;
            _accountingService = accountingService;
            _receiptsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Receipts");
            
            if (!Directory.Exists(_receiptsFolder))
            {
                Directory.CreateDirectory(_receiptsFolder);
            }
        }

        public async Task<List<Expense>> GetAllExpensesAsync()
        {
            return await _context.Expenses
                .Include(e => e.Ledger)
                .ToListAsync();
        }

        public async Task<Expense?> GetExpenseByIdAsync(int id)
        {
            return await _context.Expenses
                .Include(e => e.Ledger)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task CreateExpenseAsync(Expense expense)
        {
            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();
            
            await _accountingService.PostExpenseAsync(expense);
        }

        public async Task UpdateExpenseAsync(Expense expense)
        {
            _context.Expenses.Update(expense);
            await _context.SaveChangesAsync();
            
            // Note: In a real app, we might need to reverse the old transaction and post a new one.
            // For simplicity, we'll assume the transaction is updated or handled manually if it gets complex.
            // If expense changes significantly, we'd need more complex logic here.
        }

        public async Task DeleteExpenseAsync(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense != null)
            {
                // Optionally delete the transaction too
                if (expense.TransactionId != null)
                {
                    var transaction = await _context.AccountingTransactions
                        .Include(t => t.JournalEntries)
                        .FirstOrDefaultAsync(t => t.Id == expense.TransactionId);
                    
                    if (transaction != null)
                    {
                        _context.JournalEntries.RemoveRange(transaction.JournalEntries);
                        _context.AccountingTransactions.Remove(transaction);
                    }
                }

                _context.Expenses.Remove(expense);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<RecurringExpense>> GetActiveRecurringExpensesAsync()
        {
            return await _context.RecurringExpenses
                .Include(r => r.Ledger)
                .Where(r => r.IsActive)
                .ToListAsync();
        }

        public async Task ProcessRecurringExpensesAsync()
        {
            var now = DateTime.Now;
            var activeRecurring = await _context.RecurringExpenses
                .Where(r => r.IsActive && r.AutoCreate)
                .ToListAsync();

            foreach (var rec in activeRecurring)
            {
                // Initialize NextDueDate if null
                if (rec.NextDueDate == null)
                    rec.NextDueDate = rec.StartDate;

                while (rec.NextDueDate <= now)
                {
                    // Check EndDate
                    if (rec.EndDate != null && rec.NextDueDate > rec.EndDate)
                        break;

                    // Create Expense
                    var expense = new Expense
                    {
                        Date = rec.NextDueDate.Value,
                        Amount = rec.Amount,
                        Description = $"{rec.Name} (Recurring: {rec.Frequency})",
                        LedgerId = rec.LedgerId ?? 0,
                        Mode = rec.Mode,
                        CompanyId = rec.CompanyId
                    };
                    
                    _context.Expenses.Add(expense);
                    await _accountingService.PostExpenseAsync(expense);

                    // Update Dates
                    rec.LastGeneratedDate = rec.NextDueDate;
                    rec.NextDueDate = CalculateNextDate(rec.NextDueDate.Value, rec.Frequency);
                }
            }
            await _context.SaveChangesAsync();
        }

        private DateTime CalculateNextDate(DateTime current, string frequency)
        {
            return frequency switch
            {
                "Daily" => current.AddDays(1),
                "Weekly" => current.AddDays(7),
                "Monthly" => current.AddMonths(1),
                "Yearly" => current.AddYears(1),
                _ => current.AddMonths(1)
            };
        }

        public async Task CreateRecurringExpenseAsync(RecurringExpense recurring)
        {
            _context.RecurringExpenses.Add(recurring);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateRecurringExpenseAsync(RecurringExpense recurring)
        {
            _context.RecurringExpenses.Update(recurring);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteRecurringExpenseAsync(int id)
        {
            var rec = await _context.RecurringExpenses.FindAsync(id);
            if (rec != null)
            {
                _context.RecurringExpenses.Remove(rec);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<string> SaveReceiptAsync(string sourcePath)
        {
            if (!File.Exists(sourcePath)) return string.Empty;

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(sourcePath);
            var destinationPath = Path.Combine(_receiptsFolder, fileName);
            
            await Task.Run(() => File.Copy(sourcePath, destinationPath));
            
            return destinationPath;
        }
    }
}
