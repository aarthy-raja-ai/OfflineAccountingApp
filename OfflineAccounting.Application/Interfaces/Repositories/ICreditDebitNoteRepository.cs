using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface ICreditNoteRepository : IGenericRepository<CreditNote>
    {
        Task<CreditNote?> GetWithItemsAsync(int id);
        Task<IEnumerable<CreditNote>> GetByPartyIdAsync(int partyId);
        Task<IEnumerable<CreditNote>> GetByInvoiceIdAsync(int invoiceId);
        Task<string> GetNextCreditNoteNumberAsync();
    }

    public interface IDebitNoteRepository : IGenericRepository<DebitNote>
    {
        Task<DebitNote?> GetWithItemsAsync(int id);
        Task<IEnumerable<DebitNote>> GetByPartyIdAsync(int partyId);
        Task<IEnumerable<DebitNote>> GetByPurchaseIdAsync(int purchaseId);
        Task<string> GetNextDebitNoteNumberAsync();
    }
}
