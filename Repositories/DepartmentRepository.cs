using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly AppDbContext _context;

        public DepartmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Department>> GetAll()
        {
            return await _context.departments
                .Include(d => d.Designations)
                .ToListAsync();
        }
        public async Task<Department?> GetById(int id)
        {
            return await _context.departments
                .Include(d => d.Designations)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
        public async Task<Department?> GetByName(string name)
        {
            return await _context.departments
                .FirstOrDefaultAsync(d => d.DepartmentName == name);
        }

        public async Task Create(Department department)
        {
            await _context.departments.AddAsync(department);
            await _context.SaveChangesAsync();
        }

        public async Task Update(Department department)
        {
            _context.departments.Update(department);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(int id)
        {
            var department = await _context.departments.FindAsync(id);
            if (department != null)
            {
                _context.departments.Remove(department);
                await _context.SaveChangesAsync();
            }
        }
    }
}
