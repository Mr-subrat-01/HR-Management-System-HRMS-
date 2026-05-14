using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;

namespace HRMS.Models
{
    public class User
    {
        [Key]
        public Guid Id { get; set; }
        [Required, MaxLength(100)]
        public string Username { get; set; }
        [Required, MaxLength(256)]
        public string Password { get; set; }
        [Required]
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; }
        public DateTime? LastLogin { get; set; }
        public virtual Role Role { get; set; }
    }

    public class LoginRequest
    {
        [Required, MaxLength(100)]
        public string Username { get; set; } 
        [Required, MaxLength(100)]
        public string Password { get; set; }
        public bool RememberMe { get; set; } = false;
    }
}
