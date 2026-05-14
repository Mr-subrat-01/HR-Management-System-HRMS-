using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IDesignationRepository
    {
        Task<Designation?> GetById(int id);
        Task<Designation?> GetByName(string name);
        Task<List<Designation>> GetAll();
        Task<Designation?> GetByNameAndDepartment(string name, int departmentId);
        Task<List<Designation>> GetByDepartment(int departmentId);
        Task Create(Designation designation);
        Task Update(Designation designation);
        Task Delete(int id);

    }
}
