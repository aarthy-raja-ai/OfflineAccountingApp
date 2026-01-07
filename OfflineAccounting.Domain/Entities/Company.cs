using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Company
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
        
        public string? LegalName { get; set; }
        public string? PAN { get; set; }
        public string? BusinessType { get; set; }
        public string? State { get; set; }
        public string? GstType { get; set; }
        public string? LogoPath { get; set; }
        public DateTime? FinancialYearStart { get; set; }

        public string? InvoiceTemplate { get; set; } = "Classic"; // Classic, Modern, Minimal
        public string? InvoiceSize { get; set; } = "A4"; // A4, A5, B5, Thermal
        public string? CustomTerms { get; set; }

        // Backup Settings
        public string? BackupFrequency { get; set; } = "Weekly"; // Daily, Weekly, Monthly, Manual
        public string? BackupPath { get; set; }
        public DateTime? LastBackupDate { get; set; }
        public int BackupRetainVersions { get; set; } = 5;
        public bool AutoBackupEnabled { get; set; } = false;

        // Settings or metadata handle here
        public bool IsRegistered { get; set; } = false;
        public bool ExpenseCategoriesSeeded { get; set; } = false;

        public List<User> Users { get; set; } = new List<User>();
    }
}
