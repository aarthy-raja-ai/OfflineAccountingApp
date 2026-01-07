using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Ledger
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Group { get; set; } = string.Empty; // e.g., "Asset", "Liability", "Income", "Expense"

        public decimal OpeningBalance { get; set; }
        
        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        public List<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();
    }
}
