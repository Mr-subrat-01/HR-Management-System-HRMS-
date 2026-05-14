using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class Notification
    {
        [Key]
        public Guid Id { get; set; }

        [Required, ForeignKey(nameof(ToUser))]
        public Guid ToUserId { get; set; }

        [Required, MaxLength(1000)]
        public string Message { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedOn { get; set; }

        [MaxLength(50)]
        public string RelatedEntity { get; set; }

        public Guid? RelatedEntityId { get; set; }

        public virtual User ToUser { get; set; }
    }
}
