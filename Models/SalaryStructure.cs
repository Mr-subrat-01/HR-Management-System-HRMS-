using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class SalaryStructure
    {
        [Key]
        public Guid Id { get; set; }

        [Required, ForeignKey(nameof(Employee))]
        public Guid EmployeeId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Basic { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal HRA { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DA { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal OtherAllowance { get; set; } = 0;

        [Required]
        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Employee Employee { get; set; }
    }

    public class SalaryStructureRequest
    {
        public Guid EmployeeId { get; set; }
        public decimal Basic { get; set; }
        public decimal HRA { get; set; }
        public decimal DA { get; set; }
        public decimal OtherAllowance { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SalaryStructureUpdateRequest : SalaryStructureRequest
    {
        public Guid Id { get; set; }
    }
}
