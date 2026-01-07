using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class StockAdjustment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public DateTime Date { get; set; }

        [Required]
        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;

        public decimal Quantity { get; set; } // Positive for Addition, Negative for Deduction
        
        [Required]
        public string Reason { get; set; } = string.Empty; // e.g., "Correction", "Damage", "Return"

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
