using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class PurchaseRepository : GenericRepository<Purchase>, IPurchaseRepository
    {
        public PurchaseRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<int> GetNextPurchaseNumberAsync()
        {
            var count = await _context.Purchases.CountAsync();
            return count + 1;
        }

        public override async Task<Purchase?> GetByIdAsync(int id)
        {
            return await _context.Purchases
                .Include(p => p.Items)
                .Include(p => p.Party)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public override async Task<IEnumerable<Purchase>> GetAllAsync()
        {
            return await _context.Purchases
                .Include(p => p.Party)
                .Include(p => p.Items)
                .OrderByDescending(p => p.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<Purchase>> GetByPartyIdAsync(int partyId)
        {
            return await _context.Purchases
                .Where(p => p.PartyId == partyId)
                .Include(p => p.Items)
                .OrderByDescending(p => p.Date)
                .ToListAsync();
        }
    }
}
