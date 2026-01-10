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

        public override async Task<Invoice?> GetByIdAsync(int id)
        {
            return await _context.Invoices
                .Include(i => i.Items)
                .ThenInclude(ii => ii.Item)
                .Include(i => i.Party)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<Invoice?> GetInvoiceWithItemsAsync(int id) => await GetByIdAsync(id);

        public override async Task<IEnumerable<Invoice>> GetAllAsync()
        {
            return await _context.Invoices
                .Include(i => i.Party)
                .Include(i => i.Items)
                .OrderByDescending(i => i.Date)
                .ToListAsync();
        }

        public async Task<int> GetNextInvoiceNumberAsync()
        {
            // Use database transaction with serializable isolation for safety
            using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);
            try
            {
                var lastInvoice = await _context.Invoices.OrderByDescending(i => i.Id).FirstOrDefaultAsync();
                var nextId = (lastInvoice?.Id ?? 0) + 1;
                await transaction.CommitAsync();
                return nextId;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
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

