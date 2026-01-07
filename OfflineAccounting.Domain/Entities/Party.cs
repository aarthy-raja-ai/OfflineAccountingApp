using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Party
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? GSTIN { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? Email { get; set; }
        public string? State { get; set; }
        public string? City { get; set; }
        public string? PinCode { get; set; }
        public string? PAN { get; set; }
        
        // "Customer" or "Vendor"
        public string? Type { get; set; } 

        public decimal OpeningBalance { get; set; } // +ve for receivable, -ve for payable
        public decimal CurrentBalance { get; set; }
        
        public string? UpiId { get; set; } // UPI ID for payments (e.g., name@upi)

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
