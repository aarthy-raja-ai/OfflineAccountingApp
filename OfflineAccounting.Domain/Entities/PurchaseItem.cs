using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class PurchaseItem
    {
        [Key]
        public int Id { get; set; }

        public int PurchaseId { get; set; }
        public Purchase Purchase { get; set; } = null!;

        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;

        public string ItemName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        
        // GST Breakdown
        public decimal CGST { get; set; }
        public decimal SGST { get; set; }
        public decimal IGST { get; set; }

        public decimal Total { get; set; }
    }
}
