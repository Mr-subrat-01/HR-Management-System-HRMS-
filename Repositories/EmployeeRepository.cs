using HRMS.Data;
using HRMS.Models;
using HRMS.Models.Utils;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Employee>> GetAll()
        {
            return await _context.employees
                .Include(e => e.User)
                .Include(e => e.Department)
                .Include(e => e.Designation)
                .Include(e => e.ReportingManager)
                .ToListAsync();
        }
        public async Task<PaginatedResult<Employee>> GetPaginated(PaginationParams paginationParams)
        {
            var query = _context.employees
                .Include(e => e.User)
                    .ThenInclude(u => u.Role)
                .Include(e => e.Department)
                .Include(e => e.Designation)
                .Include(e => e.ReportingManager)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(paginationParams.SearchTerm))
            {
                var searchTerm = paginationParams.SearchTerm.ToLower();
                query = query.Where(e =>
                    e.Name.ToLower().Contains(searchTerm) ||
                    (e.Email != null && e.Email.ToLower().Contains(searchTerm)) ||
                    (e.Phone != null && e.Phone.Contains(searchTerm)) ||
                    (e.Department != null && e.Department.DepartmentName.ToLower().Contains(searchTerm)) ||
                    (e.Designation != null && e.Designation.DesignationName.ToLower().Contains(searchTerm))
                );
            }

            var totalRecords = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(totalRecords / (double)paginationParams.PageSize);

            var employees = await query
                .OrderByDescending(e => e.User.CreatedDate)
                .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
                .Take(paginationParams.PageSize)
                .ToListAsync();

            return new PaginatedResult<Employee>
            {
                Data = employees,
                TotalRecords = totalRecords,
                TotalPages = totalPages,
                CurrentPage = paginationParams.PageNumber,
                PageSize = paginationParams.PageSize
            };
        }
        public async Task<Employee?> GetById(Guid id)
        {
            return await _context.employees
                .Include(e => e.User)
                    .ThenInclude(r=>r.Role)
                .Include(e => e.Department)
                .Include(e => e.Designation)
                .Include(e => e.ReportingManager)
                .FirstOrDefaultAsync(e => e.Id == id);
        }
        public async Task<Employee?> GetByUserId(Guid userId)
        {
            return await _context.employees
                .Include(e => e.User)
                    .ThenInclude(r=>r.Role)
                .Include(e => e.Department)
                .Include(e => e.Designation)
                .Include(e => e.ReportingManager)
                .FirstOrDefaultAsync(e => e.UserId == userId);
        }

        public async Task<Employee?> GetByEmail(string email)
        {
            return await _context.employees
                .FirstOrDefaultAsync(e => e.Email == email);
        }

        public async Task<List<Employee>> GetByDepartment(int departmentId)
        {
            return await _context.employees
                .Where(e => e.DepartmentId == departmentId)
                .Include(e => e.User)
                .Include(e => e.Designation)
                .ToListAsync();
        }

        public async Task Create(Employee employee)
        {
            await _context.employees.AddAsync(employee);
            await _context.SaveChangesAsync();
        }

        public async Task Update(Employee employee)
        {
            _context.employees.Update(employee);
            await _context.SaveChangesAsync();
        }

        public async Task Delete(Guid id)
        {
            var employee = await _context.employees.FindAsync(id);
            if (employee != null)
            {
                _context.employees.Remove(employee);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> IsDefaultHRAdmin(Guid employeeId)
        {
            var employee = await _context.employees
                .Include(e => e.User)
                    .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(e => e.Id == employeeId);
            if (employee == null) return false;
            return employee.User?.Role?.Name.Equals("HR Admin", StringComparison.OrdinalIgnoreCase) == true;
        }

    }
}
