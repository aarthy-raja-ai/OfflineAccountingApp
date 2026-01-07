using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    /// <summary>
    /// Credit Note - issued when goods are returned or invoice amount needs to be reduced
    /// </summary>
    public class CreditNote
    {
        [Key]
        public int Id { get; set; }

        public string? CreditNoteNumber { get; set; }
        public DateTime Date { get; set; }
        
        // Link to original invoice
        public int? OriginalInvoiceId { get; set; }
        public Invoice? OriginalInvoice { get; set; }

        public int PartyId { get; set; }
        public Party Party { get; set; } = null!;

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

        public List<CreditNoteItem> Items { get; set; } = new List<CreditNoteItem>();
    }

    public class CreditNoteItem
    {
        [Key]
        public int Id { get; set; }

        public int CreditNoteId { get; set; }
        public CreditNote CreditNote { get; set; } = null!;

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
