using OfflineAccounting.Domain.Entities;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IAccountingService
    {
        Task PostInvoiceAsync(Invoice invoice);
        Task PostPaymentAsync(Payment payment);
        Task PostPurchaseAsync(Purchase purchase);
        Task SeedDefaultLedgersAsync(int companyId);
        Task<Ledger> GetOrCreatePartyLedgerAsync(Party party);
        Task PostExpenseAsync(Expense expense);
    }
}
