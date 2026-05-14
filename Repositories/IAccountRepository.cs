using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IAccountRepository
    {
        Task<User?> GetUserByUsernameAsync(string username);
        Task<User?> GetUserByIdAsync(Guid userId);
        Task UpdateLastLoginAsync(Guid userId);
        Task<bool> IsUsernameExistsAsync(string username);
        Task CreateUserAsync(User user);
    }
}
