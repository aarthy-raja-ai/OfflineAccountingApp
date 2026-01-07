using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class JournalEntry
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int TransactionId { get; set; }
        public AccountingTransaction Transaction { get; set; } = null!;

        [Required]
        public int LedgerId { get; set; }
        public Ledger Ledger { get; set; } = null!;

        public decimal Amount { get; set; }
        public bool IsDebit { get; set; }

        public string? Description { get; set; }
    }
}
