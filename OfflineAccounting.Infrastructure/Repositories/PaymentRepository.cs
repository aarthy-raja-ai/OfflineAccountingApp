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
    public class PaymentRepository : GenericRepository<Payment>, IPaymentRepository
    {
        public PaymentRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByPartyAsync(int partyId)
        {
            return await _context.Payments
                .Where(p => p.PartyId == partyId)
                .OrderByDescending(p => p.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<Payment>> GetByInvoiceIdAsync(int invoiceId)
        {
            return await _context.Payments
                .Where(p => p.InvoiceId == invoiceId)
                .OrderByDescending(p => p.Date)
                .ToListAsync();
        }
    }
}
