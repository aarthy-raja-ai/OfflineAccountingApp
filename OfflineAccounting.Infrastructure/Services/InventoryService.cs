using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly AppDbContext _context;
        private readonly IStockAdjustmentRepository _stockAdjustmentRepository;
        private readonly IItemRepository _itemRepository;

        public InventoryService(AppDbContext context, IStockAdjustmentRepository stockAdjustmentRepository, IItemRepository itemRepository)
        {
            _context = context;
            _stockAdjustmentRepository = stockAdjustmentRepository;
            _itemRepository = itemRepository;
        }

        public async Task AdjustStockAsync(StockAdjustment adjustment)
        {
            // 1. Record the adjustment
            await _stockAdjustmentRepository.AddAsync(adjustment);

            // 2. Update the item's stock quantity
            var item = await _itemRepository.GetByIdAsync(adjustment.ItemId);
            if (item != null)
            {
                item.StockQuantity += adjustment.Quantity;
                await _itemRepository.UpdateAsync(item);
            }
        }
    }
}
