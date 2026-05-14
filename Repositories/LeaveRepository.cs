using HRMS.Data;
using HRMS.Models;
using HRMS.Models.Utils;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class LeaveRepository :ILeaveRepository
    {
        private readonly AppDbContext _context;
        public LeaveRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<List<LeaveType>> GetAllLeaveTypesAsync()
        {
            return await _context.LeaveTypes.ToListAsync();
        }
        public async Task<LeaveType?> GetLeaveTypeByIdAsync(Guid id)
        {
            return await _context.LeaveTypes.FindAsync(id);
        }
        public async Task AddLeaveTypeAsync(LeaveType leaveType)
        {
            try
            {
                _context.LeaveTypes.Add(leaveType);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
            }
        public async Task UpdateLeaveTypeAsync(LeaveType leaveType)
        {
            try
            {
                _context.LeaveTypes.Update(leaveType);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task DeleteLeaveTypeAsync(Guid id)
        {
            try
            {
                var leaveType = await _context.LeaveTypes.FindAsync(id);
                if (leaveType != null)
                {
                    _context.LeaveTypes.Remove(leaveType);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<bool> IsLeaveTypeExistAsync(string code, string name, Guid? id)
        {
           return await _context.LeaveTypes.AnyAsync(lt => (lt.Code == code || lt.Name == name) && lt.Id != id);
        }

        public async Task<List<Leave>> GetByEmployeeId(Guid employeeId, DateTime? fromDate = null, DateTime? toDate = null, string? status = null)
        {
            var query = _context.Leaves
                .Include(l => l.LeaveType)
                .Where(l => l.EmployeeId == employeeId)
                .AsQueryable();

            if (fromDate.HasValue)
            {
                query = query.Where(l => l.FromDate.Date >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                query = query.Where(l => l.ToDate.Date <= toDate.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(l => l.Status == status);
            }

            return await query
                .OrderByDescending(l => l.AppliedDate)
                .ThenByDescending(l => l.FromDate)
                .ToListAsync();
        }

        public async Task<List<Leave>> GetOverlappingByEmployeeId(Guid employeeId, DateTime fromDate, DateTime toDate, string? status = null)
        {
            var startDate = fromDate.Date;
            var endDate = toDate.Date;

            var query = _context.Leaves
                .Include(l => l.LeaveType)
                .Where(l => l.EmployeeId == employeeId)
                .Where(l => l.FromDate.Date <= endDate && l.ToDate.Date >= startDate)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(l => l.Status == status);
            }

            return await query
                .OrderByDescending(l => l.AppliedDate)
                .ThenByDescending(l => l.FromDate)
                .ToListAsync();
        }

        public async Task<PaginatedResult<Leave>> GetPaginated(LeavePaginationParams paginationParams)
        {
            var query = _context.Leaves
                .Include(l => l.Employee)
                    .ThenInclude(e => e.Department)
                .Include(l => l.Employee)
                    .ThenInclude(e => e.Designation)
                .Include(l => l.LeaveType)
                .AsNoTracking()
                .AsQueryable();

            if (paginationParams.FromDate.HasValue)
            {
                query = query.Where(l => l.FromDate.Date >= paginationParams.FromDate.Value.Date);
            }

            if (paginationParams.ToDate.HasValue)
            {
                query = query.Where(l => l.ToDate.Date <= paginationParams.ToDate.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(paginationParams.Status) && !paginationParams.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(l => l.Status == paginationParams.Status);
            }

            if (paginationParams.LeaveTypeId.HasValue && paginationParams.LeaveTypeId.Value != Guid.Empty)
            {
                query = query.Where(l => l.LeaveTypeId == paginationParams.LeaveTypeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(paginationParams.SearchTerm))
            {
                var searchTerm = paginationParams.SearchTerm.ToLower();
                query = query.Where(l =>
                    l.Employee.Name.ToLower().Contains(searchTerm) ||
                    (l.Employee.Email != null && l.Employee.Email.ToLower().Contains(searchTerm)) ||
                    (l.LeaveType.Name != null && l.LeaveType.Name.ToLower().Contains(searchTerm)) ||
                    (l.LeaveType.Code != null && l.LeaveType.Code.ToLower().Contains(searchTerm))
                );
            }

            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalRecords / (double)paginationParams.PageSize);

            var leaves = await query
                .OrderByDescending(l => l.AppliedDate)
                .ThenByDescending(l => l.FromDate)
                .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
                .Take(paginationParams.PageSize)
                .ToListAsync();

            return new PaginatedResult<Leave>
            {
                Data = leaves,
                TotalRecords = totalRecords,
                TotalPages = totalPages,
                CurrentPage = paginationParams.PageNumber,
                PageSize = paginationParams.PageSize
            };
        }

        public async Task<Leave?> GetLeaveByIdAsync(Guid id)
        {
            return await _context.Leaves
                .Include(l => l.LeaveType)
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task AddLeaveAsync(Leave leave)
        {
            await _context.Leaves.AddAsync(leave);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateLeaveAsync(Leave leave)
        {
            _context.Leaves.Update(leave);
            await _context.SaveChangesAsync();
        }

        public async Task<Leave?> GetLeaveByWorkflowIdAsync(Guid workflowId)
        {
            return await _context.Leaves
                .Include(l => l.LeaveType)
                .FirstOrDefaultAsync(l => l.WorkflowId == workflowId);
        }
    }
}
