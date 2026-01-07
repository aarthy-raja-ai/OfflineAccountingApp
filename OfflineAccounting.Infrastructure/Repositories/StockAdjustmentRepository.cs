using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class StockAdjustmentRepository : GenericRepository<StockAdjustment>, IStockAdjustmentRepository
    {
        public StockAdjustmentRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }
    }
}
