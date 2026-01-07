using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class Invoice
    {
        [Key]
        public int Id { get; set; }

        public string? InvoiceNumber { get; set; }
        public DateTime Date { get; set; }
        
        public int PartyId { get; set; }
        public Party Party { get; set; } = null!;

        public decimal TotalAmount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalCGST { get; set; }
        public decimal TotalSGST { get; set; }
        public decimal TotalIGST { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }

        // "Cash", "Credit", "Bank"
        public string? PaymentMode { get; set; } 
        
        public string? Notes { get; set; } // Invoice notes or special instructions
        public string? ReferenceNumber { get; set; } // PO number, reference

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public List<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    }
}
