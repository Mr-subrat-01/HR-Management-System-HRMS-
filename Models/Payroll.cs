using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class Payroll
    {
        [Key]
        public Guid Id { get; set; }
        [Required, ForeignKey(nameof(Employee))]
        public Guid EmployeeId { get; set; }
        // Month & Year (used instead of full date)
        [Range(1, 12)]
        public int PayrollMonth { get; set; }
        public int PayrollYear { get; set; }
        // Earnings
        [Column(TypeName = "decimal(18,2)")]
        public decimal Basic { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal HRA { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal DA { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal OtherAllowance { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal GrossSalary { get; set; }
        // Deductions
        [Column(TypeName = "decimal(18,2)")]
        public decimal PF { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal ESI { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal ProfessionalTax { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal LOP { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal LOPDays { get; set; }
        public int TotalWorkingDays { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal OtherDeductions { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalDeductions { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal NetSalary { get; set; }
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Draft";
        // Draft | Processed | Locked
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public virtual Employee Employee { get; set; }
    }

    public class PayrollRunRequest
    {
        public int PayrollMonth { get; set; }
        public int PayrollYear { get; set; }
        public decimal? DefaultProfessionalTax { get; set; }
        public decimal? DefaultOtherDeductions { get; set; }
        public List<PayrollEmployeeOverride> EmployeeOverrides { get; set; } = new();
    }

    public class PayrollEmployeeOverride
    {
        public Guid EmployeeId { get; set; }
        public decimal? LOPDays { get; set; }
        public decimal? ProfessionalTax { get; set; }
        public decimal? OtherDeductions { get; set; }
    }

    public class PayrollUpdateRequest
    {
        public Guid PayrollId { get; set; }
        public decimal Basic { get; set; }
        public decimal HRA { get; set; }
        public decimal DA { get; set; }
        public decimal OtherAllowance { get; set; }
        public decimal PF { get; set; }
        public decimal ESI { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal LOP { get; set; }
        public decimal LOPDays { get; set; }
        public decimal OtherDeductions { get; set; }
    }

    public class PayrollStatusUpdateRequest
    {
        public string Status { get; set; }
    }
}
