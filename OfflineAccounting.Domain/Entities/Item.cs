using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Item
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? HSNCode { get; set; }
        public string? Barcode { get; set; }
        public string? Group { get; set; } // Product category/group
        public string? Brand { get; set; } // Product brand
        public string? Unit { get; set; } // e.g., Pcs, Kg

        public decimal SalePrice { get; set; }
        public decimal PurchasePrice { get; set; }
        
        public decimal TaxRate { get; set; } // e.g., 18.0

        public decimal StockQuantity { get; set; }
        public decimal MinStockLevel { get; set; }

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
