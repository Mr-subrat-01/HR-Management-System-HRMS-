using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IUserRepository
    {
        Task<User?> GetById(Guid id);
        Task<User?> GetByUsername(string username);
        Task Create(User user);
        Task Update(User user);
        Task Delete(Guid id);
    }
}
