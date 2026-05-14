using HRMS.Models;

namespace HRMS.Repositories
{
    public interface ILeaveBalanceSettingRepository
    {
        Task<List<LeaveBalanceSetting>> GetAllLeaveBalanceSettingsAsync();
        Task<LeaveBalanceSetting?> GetLeaveBalanceSettingByIdAsync(Guid id);
        Task<List<LeaveBalanceSetting>> GetActiveByFinancialYearAsync(string financialYear);
        Task<List<string>> GetActiveFinancialYearsAsync();
        Task<bool> IsLeaveBalanceSettingExistAsync(Guid leaveTypeId, string financialYear, Guid? id);
        Task AddLeaveBalanceSettingAsync(LeaveBalanceSetting leaveBalanceSetting);
        Task UpdateLeaveBalanceSettingAsync(LeaveBalanceSetting leaveBalanceSetting);
        Task DeleteLeaveBalanceSettingAsync(Guid id);
    }
}
