using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class DesignationRepository : IDesignationRepository
    {
        private readonly AppDbContext _context;

        public DesignationRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Designation>> GetAll()
        {
            return await _context.designations
                .Include(d => d.Department)
                .ToListAsync();
        }

        public async Task<Designation?> GetById(int id)
        {
            return await _context.designations
                .Include(d => d.Department)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
        public async Task<Designation?> GetByName(string name)
        {
            return await _context.designations
                .FirstOrDefaultAsync(d => d.DesignationName == name);
        }

        public async Task<Designation?> GetByNameAndDepartment(string name, int departmentId)
        {
            return await _context.designations
                .FirstOrDefaultAsync(d => d.DesignationName == name && d.DepartmentId == departmentId);
        }
        public async Task<List<Designation>> GetByDepartment(int departmentId)
        {
            return await _context.designations
                .Where(d => d.DepartmentId == departmentId)
                .ToListAsync();
        }
        public async Task Create(Designation designation)
        {
            await _context.designations.AddAsync(designation);
            await _context.SaveChangesAsync();
        }

        public async Task Update(Designation designation)
        {
            _context.designations.Update(designation);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(int id)
        {
            var designation = await _context.designations.FindAsync(id);
            if (designation != null)
            {
                _context.designations.Remove(designation);
                await _context.SaveChangesAsync();
            }
        }
    }
}
