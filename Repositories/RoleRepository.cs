using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class RoleRepository : IRoleRepository
    {
        private readonly AppDbContext _context;

        public RoleRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Role>> GetAll()
        {
            return await _context.roles
                .Include(r => r.Users)
                .ToListAsync();
        }
        public async Task<Role?> GetById(int id)
        {
            return await _context.roles
                .Include(r => r.Users)
                .FirstOrDefaultAsync(r => r.Id == id);
        }
        public async Task Update(Role role)
        {
            _context.roles.Update(role);
            await _context.SaveChangesAsync();
        }
    }
}
