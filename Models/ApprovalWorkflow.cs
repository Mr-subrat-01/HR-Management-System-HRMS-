using System.ComponentModel.DataAnnotations;

namespace HRMS.Models
{
    public class ApprovalWorkflow
    {
        [Key]
        public Guid Id { get; set; }
        [Required, MaxLength(50)]
        public string EntityType { get; set; }
        [Required]
        public Guid EntityId { get; set; }
        [Required, MaxLength(50)]
        public string CurrentStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public string? OldDataJson { get; set; }
        public string? NewDataJson { get; set; }
        public virtual ICollection<ApprovalStep> ApprovalSteps { get; set; }
    }
}
