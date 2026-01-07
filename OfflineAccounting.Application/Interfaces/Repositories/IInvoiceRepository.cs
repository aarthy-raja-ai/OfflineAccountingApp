using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IInvoiceRepository : IGenericRepository<Invoice>
    {
        Task<Invoice?> GetInvoiceWithItemsAsync(int id);
        Task<int> GetNextInvoiceNumberAsync();
        Task<IEnumerable<Invoice>> GetByPartyIdAsync(int partyId);
    }
}

