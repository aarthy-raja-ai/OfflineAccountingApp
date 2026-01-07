using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IExpenseService
    {
        Task<List<Expense>> GetAllExpensesAsync();
        Task<Expense?> GetExpenseByIdAsync(int id);
        Task CreateExpenseAsync(Expense expense);
        Task UpdateExpenseAsync(Expense expense);
        Task DeleteExpenseAsync(int id);
        Task<string> SaveReceiptAsync(string sourcePath);
        
        // Recurring Expenses
        Task<List<RecurringExpense>> GetActiveRecurringExpensesAsync();
        Task ProcessRecurringExpensesAsync();
        Task CreateRecurringExpenseAsync(RecurringExpense recurring);
        Task UpdateRecurringExpenseAsync(RecurringExpense recurring);
        Task DeleteRecurringExpenseAsync(int id);
    }
}
