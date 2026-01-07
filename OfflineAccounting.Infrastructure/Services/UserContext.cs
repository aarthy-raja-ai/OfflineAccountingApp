using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OfflineAccounting.Infrastructure.Services
{
    public class UserContext : IUserContext, INotifyPropertyChanged
    {
        private User? _currentUser;
        private Company? _activeCompany;

        public User? CurrentUser
        {
            get => _currentUser;
            set
            {
                if (_currentUser != value)
                {
                    _currentUser = value;
                    OnPropertyChanged();
                }
            }
        }

        public Company? ActiveCompany
        {
            get => _activeCompany;
            set
            {
                if (_activeCompany != value)
                {
                    _activeCompany = value;
                    OnPropertyChanged();
                    ActiveCompanyChanged?.Invoke();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action? ActiveCompanyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

