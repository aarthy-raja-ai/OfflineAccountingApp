using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Purchase
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string PurchaseNumber { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public int PartyId { get; set; }
        public Party Party { get; set; } = null!;

        public List<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();

        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        
        // GST Breakdown
        public decimal TotalCGST { get; set; }
        public decimal TotalSGST { get; set; }
        public decimal TotalIGST { get; set; }

        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }

        public string? PaymentMode { get; set; } // Cash, Bank, Credit
        public string? ReferenceNumber { get; set; } // Bill No from vendor

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
