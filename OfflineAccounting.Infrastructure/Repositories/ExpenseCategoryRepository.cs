using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class ExpenseCategoryRepository : GenericRepository<ExpenseCategory>, IExpenseCategoryRepository
    {
        public ExpenseCategoryRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }
    }
}
