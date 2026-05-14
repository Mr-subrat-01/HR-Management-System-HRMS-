using System.ComponentModel.DataAnnotations;

namespace HRMS.Models
{
    public class AttendanceSettings
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public TimeSpan ShiftStartTime { get; set; } = new TimeSpan(10, 0, 0);

        [Required]
        public TimeSpan ShiftEndTime { get; set; } = new TimeSpan(18, 0, 0);

        public DateTime CreatedOn { get; set; } = DateTime.Now;

        public DateTime? UpdatedOn { get; set; }
    }
}
