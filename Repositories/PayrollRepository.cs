using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class PayrollRepository : IPayrollRepository
    {
        private readonly AppDbContext _context;

        public PayrollRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Payroll>> GetByMonthYear(int month, int year)
        {
            return await _context.Payrolls
                .Include(p => p.Employee)
                    .ThenInclude(e => e.Department)
                .Include(p => p.Employee)
                    .ThenInclude(e => e.Designation)
                .Include(p => p.Employee)
                    .ThenInclude(e => e.User)
                .Where(p => p.PayrollMonth == month && p.PayrollYear == year)
                .OrderBy(p => p.Employee.Name)
                .ToListAsync();
        }

        public async Task<List<Payroll>> GetByEmployeeId(Guid employeeId)
        {
            return await _context.Payrolls
                .Include(p => p.Employee)
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.PayrollYear)
                .ThenByDescending(p => p.PayrollMonth)
                .ToListAsync();
        }

        public async Task<Payroll?> GetById(Guid id)
        {
            return await _context.Payrolls
                .Include(p => p.Employee)
                    .ThenInclude(e => e.User)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task CreateRange(List<Payroll> payrolls)
        {
            if (payrolls.Count == 0)
            {
                return;
            }

            await _context.Payrolls.AddRangeAsync(payrolls);
            await _context.SaveChangesAsync();
        }

        public async Task Update(Payroll payroll)
        {
            _context.Payrolls.Update(payroll);
            await _context.SaveChangesAsync();
        }
    }
}
