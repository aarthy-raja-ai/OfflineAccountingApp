using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    /// <summary>
    /// Represents a permission for a specific module and action.
    /// </summary>
    public class Permission
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;

        /// <summary>
        /// Module name: Dashboard, Invoice, Payment, Party, Item, Expense, Purchase, Report, Settings
        /// </summary>
        [Required]
        public string Module { get; set; } = string.Empty;

        /// <summary>
        /// Whether the user can view this module
        /// </summary>
        public bool CanView { get; set; } = false;

        /// <summary>
        /// Whether the user can create new records
        /// </summary>
        public bool CanCreate { get; set; } = false;

        /// <summary>
        /// Whether the user can edit existing records
        /// </summary>
        public bool CanEdit { get; set; } = false;

        /// <summary>
        /// Whether the user can delete records
        /// </summary>
        public bool CanDelete { get; set; } = false;

        /// <summary>
        /// Whether the user can export data
        /// </summary>
        public bool CanExport { get; set; } = false;
    }
}
