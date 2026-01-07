using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class ExpenseCategory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Icon { get; set; } // Icon code for UI display
        public string? Color { get; set; } // Hex color for UI display
        
        public string? Description { get; set; }
        
        public bool IsDefault { get; set; } // System default categories
        public bool IsActive { get; set; } = true;

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
