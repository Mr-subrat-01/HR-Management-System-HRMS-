using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    [Table("Holidays")]
    public class Holiday
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public DateTime HolidayDate { get; set; }

        [Required, MaxLength(200)]
        public string HolidayName { get; set; }

        [Required, MaxLength(200)]
        public string HolidayType { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedOn { get; set; } = DateTime.Now;
    }
}
