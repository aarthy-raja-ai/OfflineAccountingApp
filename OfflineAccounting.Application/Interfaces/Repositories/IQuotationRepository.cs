using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IQuotationRepository : IGenericRepository<Quotation>
    {
        Task<string> GetNextQuotationNumberAsync();
        Task<IEnumerable<Quotation>> GetByPartyAsync(int partyId);
    }
}
