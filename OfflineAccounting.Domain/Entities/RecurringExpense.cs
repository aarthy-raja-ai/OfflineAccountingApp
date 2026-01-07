using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class RecurringExpense
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public decimal Amount { get; set; }

        public string? Description { get; set; }

        // Link to category
        public int? CategoryId { get; set; }
        public ExpenseCategory? Category { get; set; }

        // Link to ledger for accounting
        public int? LedgerId { get; set; }
        public Ledger? Ledger { get; set; }

        [Required]
        public string Mode { get; set; } = "Cash"; // Cash, Bank, UPI

        // Recurrence settings
        [Required]
        public string Frequency { get; set; } = "Monthly"; // Daily, Weekly, Monthly, Yearly

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? NextDueDate { get; set; }
        public DateTime? LastGeneratedDate { get; set; }

        public bool IsActive { get; set; } = true;
        public bool AutoCreate { get; set; } = false; // Auto-create expense on due date

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
