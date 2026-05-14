using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class ApprovalStep
    {
        [Key]
        public Guid Id { get; set; }

        [Required, ForeignKey(nameof(Workflow))]
        public Guid WorkflowId { get; set; }

        [Required, ForeignKey(nameof(Approver))]
        public Guid ApproverId { get; set; }

        [Required]
        public int StepNumber { get; set; }

        [Required, MaxLength(50)]
        public string Status { get; set; }

        [MaxLength(20)]
        public string Action { get; set; }

        public DateTime? ActionDate { get; set; }

        [MaxLength(500)]
        public string Remarks { get; set; }

        public virtual ApprovalWorkflow Workflow { get; set; }
        public virtual User Approver { get; set; }
    }

}
