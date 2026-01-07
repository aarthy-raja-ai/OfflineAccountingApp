using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class RecurringExpenseRepository : GenericRepository<RecurringExpense>, IRecurringExpenseRepository
    {
        public RecurringExpenseRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }
    }
}
