using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly AppDbContext _context;
        public AccountRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task CreateUserAsync(User user)
        {
            await _context.users.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            return await _context.users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _context.users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<bool> IsUsernameExistsAsync(string username)
        {
           return await _context.users.AnyAsync(u => u.Username == username);
        }

        public async Task UpdateLastLoginAsync(Guid userId)
        {
           var user = await _context.users.FindAsync(userId);
           if(user != null)
              {
                 user.LastLogin = DateTime.UtcNow;
                 _context.users.Update(user);
                 await _context.SaveChangesAsync();
            }
        }
    }
}
