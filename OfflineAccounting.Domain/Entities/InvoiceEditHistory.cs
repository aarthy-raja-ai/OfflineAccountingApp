using System;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class InvoiceEditHistory
    {
        [Key]
        public int Id { get; set; }

        public int InvoiceId { get; set; }
        public Invoice Invoice { get; set; } = null!;

        public string FieldName { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }

        public DateTime EditedAt { get; set; }
        public string? EditedBy { get; set; }
        
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
