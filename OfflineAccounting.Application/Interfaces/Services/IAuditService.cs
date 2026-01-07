using System.Threading.Tasks;

namespace OfflineAccounting.Application.Interfaces.Services
{
    public interface IAuditService
    {
        Task LogActionAsync(string action, string entityName, string entityId, string details);
    }
}
