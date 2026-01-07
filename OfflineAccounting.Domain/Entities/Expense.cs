using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Expense
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public string Description { get; set; } = string.Empty;

        [Required]
        public int LedgerId { get; set; } // The expense account (e.g., Office Rent, Salary)
        public Ledger Ledger { get; set; } = null!;

        [Required]
        public string Mode { get; set; } = "Cash"; // Cash, Bank, UPI

        public string? ReferenceNumber { get; set; } // Cheque no, Transaction ID

        public string? ReceiptPath { get; set; } // Path to attached receipt image/pdf

        // Optional link to expense category
        public int? CategoryId { get; set; }
        public ExpenseCategory? Category { get; set; }

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        // Link to the accounting transaction
        public int? TransactionId { get; set; }
        public AccountingTransaction? Transaction { get; set; }
    }
}
