using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IUserContext
    {
        User? CurrentUser { get; set; }
        Company? ActiveCompany { get; set; }
        bool IsLoggedIn => CurrentUser != null;
        bool HasActiveCompany => ActiveCompany != null;
        
        event Action? ActiveCompanyChanged;
    }
}
