using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HRMS.Models
{
    public class Department
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string DepartmentName { get; set; }
        public virtual ICollection<Employee> Employees { get; set; }
        [JsonIgnore]
        public virtual ICollection<Designation> Designations { get; set; } // Added
        //public virtual ICollection<AppraisalTemplate> AppraisalTemplates { get; set; }
    }

    public class DepartmentRequest
    {
        public int Id { get; set; }
        public string DepartmentName { get; set; }
    }
}
