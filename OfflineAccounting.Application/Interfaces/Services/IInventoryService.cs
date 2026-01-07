using OfflineAccounting.Domain.Entities;
using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IInventoryService
    {
        Task AdjustStockAsync(StockAdjustment adjustment);
    }
}
