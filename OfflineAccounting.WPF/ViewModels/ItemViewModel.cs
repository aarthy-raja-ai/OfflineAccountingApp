using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class ItemViewModel : ObservableObject
    {
        private readonly IItemRepository _itemRepository;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;

        [ObservableProperty]
        private ObservableCollection<Item> _items;

        [ObservableProperty]
        private Item _currentItem;

        [ObservableProperty]
        private bool _isEditing;

        public ItemViewModel(IItemRepository itemRepository, IUserContext userContext, IAuditService auditService)
        {
            _itemRepository = itemRepository;
            _userContext = userContext;
            _auditService = auditService;
            Items = new ObservableCollection<Item>();
            CurrentItem = new Item { Unit = "Pcs" }; // Default
            
            LoadItemsCommand.Execute(null);
        }

        [RelayCommand]
        public async Task LoadItemsAsync()
        {
            var data = await _itemRepository.GetAllAsync();
            Items.Clear();
            foreach (var item in data)
            {
                Items.Add(item);
            }
        }

        [RelayCommand]
        public async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentItem.Name)) return;

            if (CurrentItem.Id == 0)
            {
                CurrentItem.CompanyId = _userContext.ActiveCompany!.Id;
                await _itemRepository.AddAsync(CurrentItem);
                await _auditService.LogActionAsync("Create", "Item", CurrentItem.Id.ToString(), $"Created item: {CurrentItem.Name}");
                Items.Add(CurrentItem);
            }
            else
            {
                await _itemRepository.UpdateAsync(CurrentItem);
                await _auditService.LogActionAsync("Update", "Item", CurrentItem.Id.ToString(), $"Updated item: {CurrentItem.Name}");
                await LoadItemsAsync(); 
            }

            CurrentItem = new Item { Unit = "Pcs" };
            IsEditing = false;
        }

        [RelayCommand]
        public void Edit(Item item)
        {
            CurrentItem = item; 
            IsEditing = true;
        }

        [RelayCommand]
        public async Task DeleteAsync(Item item)
        {
            if (item == null) return;
            await _itemRepository.DeleteAsync(item.Id);
            await _auditService.LogActionAsync("Delete", "Item", item.Id.ToString(), $"Deleted item: {item.Name}");
            Items.Remove(item);
        }

        [RelayCommand]
        public void CancelEdit()
        {
            CurrentItem = new Item { Unit = "Pcs" };
            IsEditing = false;
        }
    }
}
