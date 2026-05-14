using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    [Table("LeaveTypes")]
    public class LeaveType
    {
        [Key]
        public Guid Id { get; set; }
        [Required, MaxLength(50)]
        public string Code { get; set; }
        [Required, MaxLength(100)]
        public string Name { get; set; }
        public bool IsCarryForward { get; set; }
        public int MaxCarryForward { get; set; }
        public bool IsPaid { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public virtual ICollection<Leave> Leaves { get; set; }
        public virtual ICollection<LeaveBalance> LeaveBalances { get; set; }
    }

    public class LeaveTypeRequest
    {
        [Required]
        [MaxLength(10)]
        [MinLength(2)]
        public string Code { get; set; }
        [Required]
        public string Name { get; set; }
        public bool IsCarryForward { get; set; }
        public int MaxCarryForward { get; set; }
        public bool IsPaid { get; set; } = true;
        public bool IsActive { get; set; } = true;
    }
}