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
    public class CreditNoteRepository : GenericRepository<CreditNote>, ICreditNoteRepository
    {
        public CreditNoteRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<CreditNote?> GetWithItemsAsync(int id)
        {
            return await _context.CreditNotes
                .Include(c => c.Items)
                    .ThenInclude(i => i.Item)
                .Include(c => c.Party)
                .Include(c => c.OriginalInvoice)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<IEnumerable<CreditNote>> GetByPartyIdAsync(int partyId)
        {
            return await _context.CreditNotes
                .Where(c => c.PartyId == partyId)
                .Include(c => c.Items)
                .OrderByDescending(c => c.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<CreditNote>> GetByInvoiceIdAsync(int invoiceId)
        {
            return await _context.CreditNotes
                .Where(c => c.OriginalInvoiceId == invoiceId)
                .Include(c => c.Items)
                .ToListAsync();
        }

        public async Task<string> GetNextCreditNoteNumberAsync()
        {
            var count = await _context.CreditNotes.CountAsync();
            return $"CN-{(count + 1):D5}";
        }
    }

    public class DebitNoteRepository : GenericRepository<DebitNote>, IDebitNoteRepository
    {
        public DebitNoteRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<DebitNote?> GetWithItemsAsync(int id)
        {
            return await _context.DebitNotes
                .Include(d => d.Items)
                    .ThenInclude(i => i.Item)
                .Include(d => d.Party)
                .Include(d => d.OriginalPurchase)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<IEnumerable<DebitNote>> GetByPartyIdAsync(int partyId)
        {
            return await _context.DebitNotes
                .Where(d => d.PartyId == partyId)
                .Include(d => d.Items)
                .OrderByDescending(d => d.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<DebitNote>> GetByPurchaseIdAsync(int purchaseId)
        {
            return await _context.DebitNotes
                .Where(d => d.OriginalPurchaseId == purchaseId)
                .Include(d => d.Items)
                .ToListAsync();
        }

        public async Task<string> GetNextDebitNoteNumberAsync()
        {
            var count = await _context.DebitNotes.CountAsync();
            return $"DN-{(count + 1):D5}";
        }
    }
}
