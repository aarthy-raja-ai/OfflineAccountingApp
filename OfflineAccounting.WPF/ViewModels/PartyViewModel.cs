using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class PartyViewModel : ObservableObject
    {
        private readonly IPartyRepository _partyRepository;
        private readonly IUserContext _userContext;
        private readonly IAuditService _auditService;

        [ObservableProperty]
        private ObservableCollection<Party> _parties;

        [ObservableProperty]
        private Party _currentParty;

        [ObservableProperty]
        private bool _isEditing;

        [ObservableProperty]
        private string _searchText = string.Empty;

        private System.Collections.Generic.List<Party> _allParties = new();

        public System.Collections.Generic.List<string> States => Domain.Constants.Constants.IndianStates;

        public PartyViewModel(IPartyRepository partyRepository, IUserContext userContext, IAuditService auditService)
        {
            _partyRepository = partyRepository;
            _userContext = userContext;
            _auditService = auditService;
            Parties = new ObservableCollection<Party>();
            CurrentParty = new Party { Type = "Customer" }; // Default
            
            LoadPartiesCommand.Execute(null);
        }

        [RelayCommand]
        public async Task LoadPartiesAsync()
        {
            var data = await _partyRepository.GetAllAsync();
            _allParties = data.ToList();
            ApplyFilter();
        }

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var filtered = string.IsNullOrWhiteSpace(SearchText) 
                ? _allParties 
                : _allParties.Where(p => p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) || 
                                         (p.PhoneNumber?.Contains(SearchText) ?? false)).ToList();

            Parties.Clear();
            foreach (var item in filtered)
            {
                Parties.Add(item);
            }
        }

        [RelayCommand]
        public async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentParty.Name)) return;

            if (CurrentParty.Id == 0)
            {
                CurrentParty.CompanyId = _userContext.ActiveCompany!.Id;
                await _partyRepository.AddAsync(CurrentParty);
                await _auditService.LogActionAsync("Create", "Party", CurrentParty.Id.ToString(), $"Created party: {CurrentParty.Name}");
                Parties.Add(CurrentParty);
            }
            else
            {
                await _partyRepository.UpdateAsync(CurrentParty);
                await _auditService.LogActionAsync("Update", "Party", CurrentParty.Id.ToString(), $"Updated party: {CurrentParty.Name}");
                await LoadPartiesAsync(); // Refresh to be safe
            }

            // Reset form
            CurrentParty = new Party { Type = "Customer" };
            IsEditing = false;
        }

        [RelayCommand]
        public void Edit(Party party)
        {
            CurrentParty = party; // In real app, might want to clone to avoid live edits
            IsEditing = true;
        }

        [RelayCommand]
        public async Task DeleteAsync(Party party)
        {
            if (party == null) return;
            await _partyRepository.DeleteAsync(party.Id);
            await _auditService.LogActionAsync("Delete", "Party", party.Id.ToString(), $"Deleted party: {party.Name}");
            Parties.Remove(party);
        }

        [RelayCommand]
        public void CancelEdit()
        {
            CurrentParty = new Party { Type = "Customer" };
            IsEditing = false;
        }
    }
}
