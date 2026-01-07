using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    /// <summary>
    /// Debit Note - issued to vendors when purchase goods are returned or purchase amount needs to be reduced
    /// </summary>
    public class DebitNote
    {
        [Key]
        public int Id { get; set; }

        public string? DebitNoteNumber { get; set; }
        public DateTime Date { get; set; }
        
        // Link to original purchase
        public int? OriginalPurchaseId { get; set; }
        public Purchase? OriginalPurchase { get; set; }

        public int PartyId { get; set; }
        public Party Party { get; set; } = null!;  // Vendor

        public string Reason { get; set; } = string.Empty;
        
        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalCGST { get; set; }
        public decimal TotalSGST { get; set; }
        public decimal TotalIGST { get; set; }

        // Status: "Draft", "Issued", "Applied", "Cancelled"
        public string Status { get; set; } = "Draft";

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public List<DebitNoteItem> Items { get; set; } = new List<DebitNoteItem>();
    }

    public class DebitNoteItem
    {
        [Key]
        public int Id { get; set; }

        public int DebitNoteId { get; set; }
        public DebitNote DebitNote { get; set; } = null!;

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
