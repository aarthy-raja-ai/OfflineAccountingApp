using OfflineAccounting.Domain.Entities;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface ICompanyRepository : IGenericRepository<Company>
    {
        Task<Company?> GetDefaultCompanyAsync();
    }
}
