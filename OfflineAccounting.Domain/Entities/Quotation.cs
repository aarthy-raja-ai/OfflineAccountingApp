using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class Quotation
    {
        [Key]
        public int Id { get; set; }

        public string? QuotationNumber { get; set; }
        public DateTime Date { get; set; }
        public DateTime? ValidUntil { get; set; }
        
        public int PartyId { get; set; }
        public Party Party { get; set; } = null!;

        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalCGST { get; set; }
        public decimal TotalSGST { get; set; }
        public decimal TotalIGST { get; set; }

        // Status: "Draft", "Sent", "Accepted", "Rejected", "Converted", "Expired"
        public string Status { get; set; } = "Draft";

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public List<QuotationItem> Items { get; set; } = new List<QuotationItem>();
    }

    public class QuotationItem
    {
        [Key]
        public int Id { get; set; }

        public int QuotationId { get; set; }
        public Quotation Quotation { get; set; } = null!;

        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;
        public string ItemName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal CGST { get; set; }
        public decimal SGST { get; set; }
        public decimal IGST { get; set; }
        public decimal Total { get; set; }
    }
}
