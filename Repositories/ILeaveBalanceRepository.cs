using HRMS.Models;

namespace HRMS.Repositories
{
    public interface ILeaveBalanceRepository
    {
        Task<List<LeaveBalance>> GetByEmployeeId(Guid employeeId, string? financialYear = null);
        Task<List<string>> GetFinancialYearsByEmployeeId(Guid employeeId);
        Task<LeaveBalance?> GetByEmployeeLeaveTypeYearAsync(Guid employeeId, Guid leaveTypeId, string financialYear);
        Task AddLeaveBalanceAsync(LeaveBalance leaveBalance);
        Task UpdateLeaveBalanceAsync(LeaveBalance leaveBalance);
        Task UpsertLeaveBalancesAsync(Guid employeeId, IEnumerable<LeaveBalanceAllocationRequest> allocations);
    }
}
