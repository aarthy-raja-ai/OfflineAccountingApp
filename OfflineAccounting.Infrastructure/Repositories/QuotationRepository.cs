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
    public class QuotationRepository : GenericRepository<Quotation>, IQuotationRepository
    {
        public QuotationRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<IEnumerable<Quotation>> GetByPartyAsync(int partyId)
        {
            return await _context.Quotations
                .Include(q => q.Items)
                .Where(q => q.PartyId == partyId)
                .ToListAsync();
        }

        public async Task<string> GetNextQuotationNumberAsync()
        {
            var count = await _context.Quotations.IgnoreQueryFilters().CountAsync();
            return (count + 1).ToString("D4");
        }

        public override async Task<Quotation?> GetByIdAsync(int id)
        {
            return await _context.Quotations
                .Include(q => q.Items)
                .Include(q => q.Party)
                .FirstOrDefaultAsync(q => q.Id == id);
        }

        public override async Task<IEnumerable<Quotation>> GetAllAsync()
        {
            return await _context.Quotations
                .Include(q => q.Party)
                .Include(q => q.Items)
                .OrderByDescending(q => q.Date)
                .ToListAsync();
        }
    }
}
