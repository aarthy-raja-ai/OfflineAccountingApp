using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class LedgerRepository : GenericRepository<Ledger>, ILedgerRepository
    {
        public LedgerRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }
    }
}
