using System.ComponentModel.DataAnnotations;

namespace HRMS.Models
{
    public class Role
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(50)]
        public string Name { get; set; }
        public bool IsActive { get; set; } = true;
        public virtual ICollection<User> Users { get; set; }
    }
    public class RoleRequest
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }
}
