using OfflineAccounting.Domain.Entities;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Repositories
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByUsernameAsync(string username);
    }
}

