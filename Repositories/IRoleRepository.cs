using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IRoleRepository
    {
        Task<List<Role>> GetAll();
        Task<Role?> GetById(int id);
        Task Update(Role role);
    }
}
