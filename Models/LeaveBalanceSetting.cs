using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class LeaveBalanceSetting
    {
        [Key]
        public Guid Id { get; set; }
        [Required, ForeignKey(nameof(LeaveType))]
        public Guid LeaveTypeId { get; set; }
        [Required, MaxLength(9)]
        public string FinancialYear { get; set; }
        [Required]
        public decimal DefaultAllocated { get; set; }
        public bool IsActive { get; set; } = true;
        public virtual LeaveType LeaveType { get; set; }
    }

    public class LeaveBalanceSettingsRequest
    {
        [Required]
        public Guid LeaveTypeId { get; set; }
        [Required, MaxLength(9)]
        public string FinancialYear { get; set; }
        [Required]
        public decimal DefaultAllocated { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
