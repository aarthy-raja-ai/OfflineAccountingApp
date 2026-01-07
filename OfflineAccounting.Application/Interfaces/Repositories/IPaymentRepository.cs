using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IPaymentRepository : IGenericRepository<Payment>
    {
        Task<IEnumerable<Payment>> GetPaymentsByPartyAsync(int partyId);
        Task<IEnumerable<Payment>> GetByInvoiceIdAsync(int invoiceId);
    }
}
