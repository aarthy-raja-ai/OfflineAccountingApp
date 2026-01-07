using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Staff
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        
        // Role: Admin, Manager, Accountant, Sales, etc.
        public string? Role { get; set; }
        
        public DateTime? JoiningDate { get; set; }
        public decimal Salary { get; set; }
        
        // Photo stored as base64 or file path
        public string? PhotoPath { get; set; }
        
        public bool IsActive { get; set; } = true;

        public string? DocumentPaths { get; set; } // Comma-separated paths to encrypted docs
        
        // Optional: link to User for login
        public int? UserId { get; set; }
        public User? User { get; set; }

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
