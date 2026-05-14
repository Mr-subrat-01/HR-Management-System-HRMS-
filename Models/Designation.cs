using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS.Models
{
    public class Designation
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string DesignationName { get; set; }
        [Required, ForeignKey(nameof(Department))]
        public int DepartmentId { get; set; }

        public virtual Department Department { get; set; }  
        public virtual ICollection<Employee> Employees { get; set; }
    }
    public class DesignationRequest
    {
        public int Id { get; set; }
        public string DesignationName { get; set; }
        public int DepartmentId { get; set; }
    }
}
