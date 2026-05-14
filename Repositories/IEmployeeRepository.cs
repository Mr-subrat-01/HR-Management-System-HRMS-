using HRMS.Models;
using HRMS.Models.Utils;

namespace HRMS.Repositories
{
    public interface IEmployeeRepository
    {
        Task<Employee?> GetById(Guid id);
        Task<Employee?> GetByUserId(Guid userId);
        Task<Employee?> GetByEmail(string email);
        Task<List<Employee>> GetAll();
        Task<PaginatedResult<Employee>> GetPaginated(PaginationParams paginationParams);
        Task<List<Employee>> GetByDepartment(int departmentId);
        Task<bool> IsDefaultHRAdmin(Guid employeeId);
        Task Create(Employee employee);
        Task Update(Employee employee);
        Task Delete(Guid id);
    }
}
