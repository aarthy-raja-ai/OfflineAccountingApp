using System;
using System.ComponentModel.DataAnnotations;

namespace OfflineAccounting.Domain.Entities
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        public DateTime Date { get; set; }
        
        public int PartyId { get; set; } // Who paid or was paid
        public Party Party { get; set; } = null!;

        // Optional: If this payment is for a specific invoice
        public int? InvoiceId { get; set; } 
        public int? PurchaseId { get; set; }

        // "Receipt" (Money In) or "Payment" (Money Out)
        public string? Type { get; set; } 

        // "Cash", "Bank", "Cheque", "UPI"
        public string? Mode { get; set; } 

        public decimal Amount { get; set; }
        public string? ReferenceNumber { get; set; } // Check No, UPI Ref
        public string? Remarks { get; set; }

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
