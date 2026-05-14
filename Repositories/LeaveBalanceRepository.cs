using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class LeaveBalanceRepository : ILeaveBalanceRepository
    {
        private readonly AppDbContext _context;

        public LeaveBalanceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<LeaveBalance>> GetByEmployeeId(Guid employeeId, string? financialYear = null)
        {
            var query = _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .Where(lb => lb.EmployeeId == employeeId);

            if (!string.IsNullOrWhiteSpace(financialYear))
            {
                query = query.Where(lb => lb.FinancialYear == financialYear);
            }

            return await query.ToListAsync();
        }

        public async Task<List<string>> GetFinancialYearsByEmployeeId(Guid employeeId)
        {
            return await _context.LeaveBalances
                .Where(lb => lb.EmployeeId == employeeId)
                .Select(lb => lb.FinancialYear)
                .Distinct()
                .ToListAsync();
        }

        public async Task<LeaveBalance?> GetByEmployeeLeaveTypeYearAsync(Guid employeeId, Guid leaveTypeId, string financialYear)
        {
            return await _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .FirstOrDefaultAsync(lb =>
                    lb.EmployeeId == employeeId &&
                    lb.LeaveTypeId == leaveTypeId &&
                    lb.FinancialYear == financialYear);
        }

        public async Task AddLeaveBalanceAsync(LeaveBalance leaveBalance)
        {
            await _context.LeaveBalances.AddAsync(leaveBalance);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateLeaveBalanceAsync(LeaveBalance leaveBalance)
        {
            _context.LeaveBalances.Update(leaveBalance);
            await _context.SaveChangesAsync();
        }

        public async Task UpsertLeaveBalancesAsync(Guid employeeId, IEnumerable<LeaveBalanceAllocationRequest> allocations)
        {
            var allocationList = allocations
                .Where(a => a.LeaveTypeId != Guid.Empty && !string.IsNullOrWhiteSpace(a.FinancialYear))
                .ToList();

            if (allocationList.Count == 0)
            {
                return;
            }

            var years = allocationList.Select(a => a.FinancialYear).Distinct().ToList();
            var leaveTypeIds = allocationList.Select(a => a.LeaveTypeId).Distinct().ToList();

            var existing = await _context.LeaveBalances
                .Where(lb => lb.EmployeeId == employeeId
                             && years.Contains(lb.FinancialYear)
                             && leaveTypeIds.Contains(lb.LeaveTypeId))
                .ToListAsync();

            var existingMap = existing.ToDictionary(
                lb => $"{lb.LeaveTypeId}|{lb.FinancialYear}",
                lb => lb
            );

            foreach (var allocation in allocationList)
            {
                var key = $"{allocation.LeaveTypeId}|{allocation.FinancialYear}";
                if (existingMap.TryGetValue(key, out var balance))
                {
                    balance.OpeningBalance = allocation.OpeningBalance;
                    balance.RemainingDays = (decimal)Math.Max(0, allocation.OpeningBalance - balance.Used);
                }
                else
                {
                    var opening = allocation.OpeningBalance;
                    _context.LeaveBalances.Add(new LeaveBalance
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = employeeId,
                        LeaveTypeId = allocation.LeaveTypeId,
                        FinancialYear = allocation.FinancialYear,
                        OpeningBalance = opening,
                        Used = 0,
                        RemainingDays = (decimal)Math.Max(0, opening)
                    });
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}
