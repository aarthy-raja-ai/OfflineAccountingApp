using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IPartyRepository : IGenericRepository<Party>
    {
        // Add specific methods here if needed, e.g., GetByGSTINAsync
    }
}
