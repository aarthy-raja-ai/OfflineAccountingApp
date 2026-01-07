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
    public class InvoiceRepository : GenericRepository<Invoice>, IInvoiceRepository
    {
        public InvoiceRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<Invoice?> GetInvoiceWithItemsAsync(int id)
        {
            return await _context.Invoices
                .Include(i => i.Items)
                .ThenInclude(ii => ii.Item)
                .Include(i => i.Party)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<int> GetNextInvoiceNumberAsync()
        {
            // Simple auto-increment similar logic for display purposes
            var lastInvoice = await _context.Invoices.OrderByDescending(i => i.Id).FirstOrDefaultAsync();
            return (lastInvoice?.Id ?? 0) + 1;
        }

        public async Task<IEnumerable<Invoice>> GetByPartyIdAsync(int partyId)
        {
            return await _context.Invoices
                .Where(i => i.PartyId == partyId)
                .Include(i => i.Items)
                .OrderByDescending(i => i.Date)
                .ToListAsync();
        }
    }
}

