using System;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }
        
        public string Action { get; set; } = string.Empty; // "Create", "Update", "Delete", "Login"
        public string EntityName { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public int? CompanyId { get; set; }
    }
}
