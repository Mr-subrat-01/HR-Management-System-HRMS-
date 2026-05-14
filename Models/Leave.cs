using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HRMS.Models
{
    public class Leave
    {
        [Key]
        public Guid Id { get; set; }
        [Required, ForeignKey(nameof(Employee))]
        public Guid EmployeeId { get; set; }
        [Required, ForeignKey(nameof(LeaveType))]
        public Guid LeaveTypeId { get; set; }
        [Required]
        public DateTime FromDate { get; set; }
        [Required]
        public DateTime ToDate { get; set; }
        public int TotalDays { get; set; }
        [MaxLength(500)]
        public string Reason { get; set; }
        [Required, MaxLength(50)]
        public string Status { get; set; }
        public DateTime AppliedDate { get; set; }
        [ForeignKey(nameof(Workflow))]
        public Guid? WorkflowId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public virtual Employee Employee { get; set; }
        public virtual LeaveType LeaveType { get; set; }
        public virtual ApprovalWorkflow Workflow { get; set; }
    }

    public class LeaveApplyRequest
    {
        public Guid LeaveTypeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? TotalDays { get; set; }
        public string? Reason { get; set; }
        public string FinancialYear { get; set; } = string.Empty;
    }
}
