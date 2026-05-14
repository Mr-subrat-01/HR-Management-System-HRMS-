using HRMS.Models;

using HRMS.Models.Utils;

namespace HRMS.Repositories
{
    public interface ILeaveRepository
    {
        Task<List<LeaveType>> GetAllLeaveTypesAsync();
        Task<bool> IsLeaveTypeExistAsync(string code, string name,Guid? id);
        Task<LeaveType?> GetLeaveTypeByIdAsync(Guid id);
        Task AddLeaveTypeAsync(LeaveType leaveType);
        Task UpdateLeaveTypeAsync(LeaveType leaveType);
        Task DeleteLeaveTypeAsync(Guid id);
        Task<List<Leave>> GetByEmployeeId(Guid employeeId, DateTime? fromDate = null, DateTime? toDate = null, string? status = null);
        Task<List<Leave>> GetOverlappingByEmployeeId(Guid employeeId, DateTime fromDate, DateTime toDate, string? status = null);
        Task<PaginatedResult<Leave>> GetPaginated(LeavePaginationParams paginationParams);
        Task<Leave?> GetLeaveByIdAsync(Guid id);
        Task AddLeaveAsync(Leave leave);
        Task UpdateLeaveAsync(Leave leave);
        Task<Leave?> GetLeaveByWorkflowIdAsync(Guid workflowId);
    }
}
