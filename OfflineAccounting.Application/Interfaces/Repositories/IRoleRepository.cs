using OfflineAccounting.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IRoleRepository : IGenericRepository<Role>
    {
        Task<Role?> GetByNameAsync(string name);
        Task<Role?> GetWithPermissionsAsync(int roleId);
        Task<IEnumerable<Role>> GetAllWithPermissionsAsync();
        Task SeedDefaultRolesAsync();
    }
}
