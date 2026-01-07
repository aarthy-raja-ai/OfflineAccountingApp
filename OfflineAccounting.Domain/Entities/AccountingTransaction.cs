using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class AccountingTransaction
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public string? Narration { get; set; }

        // Optional link to source documents
        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; } // e.g., "Invoice", "Payment"

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public List<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();
    }
}
