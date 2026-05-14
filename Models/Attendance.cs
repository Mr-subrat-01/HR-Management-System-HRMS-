using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    [Table("Attendances")]
    public class Attendance
    {
        [Key]
        public Guid Id { get; set; }
        [Required, ForeignKey(nameof(Employee))]
        public Guid EmployeeId { get; set; }
        [Required]
        public DateTime Date { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        [MaxLength(500)]
        public string? CheckInLocation { get; set; }
        [MaxLength(500)]
        public string? CheckOutLocation { get; set; }
        [MaxLength(20)]
        public string Status { get; set; } = "Absent"; // Present, Absent, HalfDay, Leave
        public TimeSpan? WorkDuration { get; set; }
        [MaxLength(500)]
        public string? Remarks { get; set; }
        public DateTime CreatedOn { get; set; } = DateTime.Now;
        public DateTime? UpdatedOn { get; set; }
        public virtual Employee Employee { get; set; }
    }
    public class CheckInRequest
    {
        public string? Location { get; set; }
    }

    public class CheckOutRequest
    {
        public Guid AttendanceId { get; set; }
        public string? Location { get; set; }
    }
    public class UpdateStatusRequest
    {
        public Guid AttendanceId { get; set; }
        public string Status { get; set; }
        public string? Remarks { get; set; }
    }
}
