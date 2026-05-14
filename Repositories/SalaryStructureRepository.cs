using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class SalaryStructureRepository : ISalaryStructureRepository
    {
        private readonly AppDbContext _context;

        public SalaryStructureRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<SalaryStructure>> GetByEmployeeId(Guid employeeId)
        {
            return await _context.SalaryStructures
                .Where(s => s.EmployeeId == employeeId)
                .OrderByDescending(s => s.EffectiveFrom)
                .ToListAsync();
        }

        public async Task<SalaryStructure?> GetById(Guid id)
        {
            return await _context.SalaryStructures
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<SalaryStructure?> GetActiveByEmployeeId(Guid employeeId)
        {
            return await _context.SalaryStructures
                .Where(s => s.EmployeeId == employeeId && s.IsActive)
                .OrderByDescending(s => s.EffectiveFrom)
                .FirstOrDefaultAsync();
        }

        public async Task Create(SalaryStructure salaryStructure)
        {
            if (salaryStructure.IsActive)
            {
                var activeRows = await _context.SalaryStructures
                    .Where(s => s.EmployeeId == salaryStructure.EmployeeId && s.IsActive)
                    .ToListAsync();

                foreach (var row in activeRows)
                {
                    row.IsActive = false;
                }
            }

            await _context.SalaryStructures.AddAsync(salaryStructure);
            await _context.SaveChangesAsync();
        }

        public async Task Update(SalaryStructure salaryStructure)
        {
            if (salaryStructure.IsActive)
            {
                var activeRows = await _context.SalaryStructures
                    .Where(s => s.EmployeeId == salaryStructure.EmployeeId && s.Id != salaryStructure.Id && s.IsActive)
                    .ToListAsync();

                foreach (var row in activeRows)
                {
                    row.IsActive = false;
                }
            }

            _context.SalaryStructures.Update(salaryStructure);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(Guid id)
        {
            var salaryStructure = await _context.SalaryStructures.FindAsync(id);
            if (salaryStructure != null)
            {
                _context.SalaryStructures.Remove(salaryStructure);
                await _context.SaveChangesAsync();
            }
        }
    }
}
