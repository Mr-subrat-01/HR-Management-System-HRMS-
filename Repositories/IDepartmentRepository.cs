using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IDepartmentRepository
    {
        Task<Department?> GetById(int id);
        Task<Department?> GetByName(string name);
        Task<List<Department>> GetAll();
        Task Create(Department department);
        Task Update(Department department);
        Task Delete(int id);
    }
}
