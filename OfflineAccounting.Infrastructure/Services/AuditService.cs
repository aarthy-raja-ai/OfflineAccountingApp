using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Services
{
    public class AuditService : IAuditService
    {
        private readonly AppDbContext _context;
        private readonly IUserContext _userContext;

        public AuditService(AppDbContext context, IUserContext userContext)
        {
            _context = context;
            _userContext = userContext;
        }

        public async Task LogActionAsync(string action, string entityName, string entityId, string details)
        {
            var log = new AuditLog
            {
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                Username = _userContext.CurrentUser?.Username ?? "System",
                Timestamp = DateTime.Now,
                CompanyId = _userContext.ActiveCompany?.Id
            };

            await _context.AuditLogs.AddAsync(log);
            await _context.SaveChangesAsync();
        }
    }
}
