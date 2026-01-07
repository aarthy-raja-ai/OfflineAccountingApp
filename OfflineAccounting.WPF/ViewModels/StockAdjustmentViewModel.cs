using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class StockAdjustmentViewModel : ObservableObject
    {
        private readonly IInventoryService _inventoryService;
        private readonly IItemRepository _itemRepository;
        private readonly IStockAdjustmentRepository _stockAdjustmentRepository;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Item> _items;

        [ObservableProperty]
        private ObservableCollection<StockAdjustment> _recentAdjustments;

        [ObservableProperty]
        private StockAdjustment _currentAdjustment = null!;

        [ObservableProperty]
        private Item? _selectedItem;

        public StockAdjustmentViewModel(
            IInventoryService inventoryService,
            IItemRepository itemRepository,
            IStockAdjustmentRepository stockAdjustmentRepository,
            IUserContext userContext)
        {
            _inventoryService = inventoryService;
            _itemRepository = itemRepository;
            _stockAdjustmentRepository = stockAdjustmentRepository;
            _userContext = userContext;

            Items = new ObservableCollection<Item>();
            RecentAdjustments = new ObservableCollection<StockAdjustment>();

            CreateNewAdjustment();
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CreateNewAdjustment()
        {
            CurrentAdjustment = new StockAdjustment
            {
                Date = DateTime.Now,
                Quantity = 0,
                Reason = "Correction"
            };
            SelectedItem = null;
        }

        private async Task LoadDataAsync()
        {
            var items = await _itemRepository.GetAllAsync();
            Items.Clear();
            foreach (var item in items)
            {
                Items.Add(item);
            }

            var adjustments = await _stockAdjustmentRepository.GetAllAsync();
            RecentAdjustments.Clear();
            foreach (var adj in adjustments.OrderByDescending(a => a.Date).Take(20))
            {
                RecentAdjustments.Add(adj);
            }
        }

        [RelayCommand]
        public async Task SaveAdjustmentAsync()
        {
            if (SelectedItem == null)
            {
                MessageBox.Show("Please select an Item.");
                return;
            }
            if (CurrentAdjustment.Quantity == 0)
            {
                MessageBox.Show("Adjustment quantity cannot be zero.");
                return;
            }

            try
            {
                CurrentAdjustment.ItemId = SelectedItem.Id;
                CurrentAdjustment.CompanyId = _userContext.ActiveCompany!.Id;

                await _inventoryService.AdjustStockAsync(CurrentAdjustment);

                MessageBox.Show("Stock adjusted successfully!");
                CreateNewAdjustment();
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adjusting stock: {ex.Message}");
            }
        }

        [RelayCommand]
        public async Task DeleteAdjustmentAsync(StockAdjustment adjustment)
        {
            if (MessageBox.Show("Are you sure you want to delete this adjustment record? (This will NOT automatically reverse the stock change)", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _stockAdjustmentRepository.DeleteAsync(adjustment.Id);
                await LoadDataAsync();
            }
        }
    }
}
