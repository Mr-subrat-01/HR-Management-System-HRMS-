using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class Employee
    {
        [Key]
        public Guid Id { get; set; }

        [Required, ForeignKey(nameof(User))]
        public Guid UserId { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; }

        [EmailAddress, MaxLength(200)]
        public string Email { get; set; }

        [MaxLength(50)]
        public string? Phone { get; set; }

        [Required, ForeignKey(nameof(Department))]
        public int DepartmentId { get; set; }

        [Required, ForeignKey(nameof(Designation))]
        public int DesignationId { get; set; }

        [ForeignKey(nameof(ReportingManager))]
        public Guid? ReportingManagerId { get; set; }

        public DateTime? JoiningDate { get; set; }

        //[Column(TypeName = "decimal(18,2)")]
        //public decimal BasicSalary { get; set; }

        [MaxLength(50)]
        public string? Status { get; set; }

        public DateTime? ConfirmationDate { get; set; }

        [MaxLength(50)]
        public string? EmploymentType { get; set; }

        [MaxLength(20)]
        public string? PanNumber { get; set; }

        [MaxLength(20)]
        public string? AadhaarNumber { get; set; }

        [MaxLength(50)]
        public string? BankAccountNumber { get; set; }

        [MaxLength(100)]
        public string? BankName { get; set; }

        [MaxLength(11)]
        public string? IFSC { get; set; }

        [MaxLength(500)]
        public string? AppointmentLetterPath { get; set; }
 
        [MaxLength(500)]
        public string? AadhaarPath { get; set; }

        [MaxLength(500)]
        public string? PanPath { get; set; }

        [MaxLength(500)]
        public string? BankPassbookPath { get; set; }

        [MaxLength(500)]
        public string? PassportPath { get; set; }

        [MaxLength(500)]
        public string? DrivingLicensePath { get; set; }

        [MaxLength(500)]
        public string? EducationPath { get; set; }

        [MaxLength(500)]
        public string? ResumePath { get; set; }

        [MaxLength(500)]
        public string? OtherPath { get; set; }
        public virtual User User { get; set; }
        public virtual Department Department { get; set; }
        public virtual Designation Designation { get; set; }
        public virtual Employee ReportingManager { get; set; }
        public virtual ICollection<Employee> Subordinates { get; set; }
        //public virtual ICollection<Leave> Leaves { get; set; }
        //public virtual ICollection<Attendance> Attendances { get; set; }
        //public virtual ICollection<AttendanceCorrectionRequest> AttendanceCorrectionRequests { get; set; }
        //public virtual ICollection<Payroll> Payrolls { get; set; }
        //public virtual ICollection<LeaveBalance> LeaveBalances { get; set; }
        //public virtual ICollection<Appraisal> Appraisals { get; set; }
    }

    public class EmployeeOnboardingRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public int RoleId { get; set; }

        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        public int DepartmentId { get; set; }
        public int DesignationId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public DateTime? JoiningDate { get; set; }
        //public string Status { get; set; }
        //public DateTime? ConfirmationDate { get; set; }
        public string EmploymentType { get; set; }

        public decimal Basic { get; set; }
        public decimal HRA { get; set; }
        public decimal DA { get; set; }
        public decimal OtherAllowance { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; } = true;

        public string PanNumber { get; set; }
        public string AadhaarNumber { get; set; }
        public string BankAccountNumber { get; set; }
        public string BankName { get; set; }
        public string IFSC { get; set; }
        public List<LeaveBalanceAllocationRequest> LeaveBalances { get; set; } = new();
    }
    public class EmployeeUpdateRequest
    {
        public Guid Id { get; set; }
        public string Username { get; set; }
        public int RoleId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public int DepartmentId { get; set; }
        public int DesignationId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public DateTime? JoiningDate { get; set; }
        //public string Status { get; set; }
        //public DateTime? ConfirmationDate { get; set; }
        public string EmploymentType { get; set; }
        public string PanNumber { get; set; }
        public string AadhaarNumber { get; set; }
        public string BankAccountNumber { get; set; }
        public string BankName { get; set; }
        public string IFSC { get; set; }
        public List<LeaveBalanceAllocationRequest> LeaveBalances { get; set; } = new();

    }

    public class EmployeeStatusUpdateRequest
    {
        public bool IsActive { get; set; }
    }
    public class ProfileUpdateRequest
    {
        public string Phone { get; set; }
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }
        public string PanNumber { get; set; }
        public string AadhaarNumber { get; set; }
        public string IFSC { get; set; }
    }
}
