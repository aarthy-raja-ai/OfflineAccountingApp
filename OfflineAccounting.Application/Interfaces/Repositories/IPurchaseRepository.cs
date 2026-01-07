using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IPurchaseRepository : IGenericRepository<Purchase>
    {
        Task<int> GetNextPurchaseNumberAsync();
        Task<IEnumerable<Purchase>> GetByPartyIdAsync(int partyId);
    }
}
