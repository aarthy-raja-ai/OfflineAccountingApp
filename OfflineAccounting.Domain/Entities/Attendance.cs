using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfflineAccounting.Domain.Entities
{
    public class Attendance
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int StaffId { get; set; }
        public Staff Staff { get; set; } = null!;

        [Required]
        public DateTime Date { get; set; }
        
        public TimeSpan? CheckIn { get; set; }
        public TimeSpan? CheckOut { get; set; }
        
        // Status: Present, Absent, Half-Day, Leave, Holiday
        public string Status { get; set; } = "Present";
        
        public string? Notes { get; set; }

        // Calculated working hours
        public decimal WorkingHours => CheckIn.HasValue && CheckOut.HasValue 
            ? (decimal)(CheckOut.Value - CheckIn.Value).TotalHours 
            : 0;

        [Required]
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
