using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Role
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // Admin, Accountant, Staff

        /// <summary>
        /// Description of the role's purpose
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Whether this is a system role that cannot be deleted
        /// </summary>
        public bool IsSystemRole { get; set; } = false;

        public List<User> Users { get; set; } = new List<User>();
        
        /// <summary>
        /// Module-level permissions for this role
        /// </summary>
        public List<Permission> Permissions { get; set; } = new List<Permission>();
    }
}
