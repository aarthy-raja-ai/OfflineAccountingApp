using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class CompanyRepository : GenericRepository<Company>, ICompanyRepository
    {
        public CompanyRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<Company?> GetDefaultCompanyAsync()
        {
            return await _context.Companies.FirstOrDefaultAsync();
        }
    }
}
