using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class LeaveBalanceSettingRepository: ILeaveBalanceSettingRepository
    {
        private readonly AppDbContext _context;
        public LeaveBalanceSettingRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task AddLeaveBalanceSettingAsync(LeaveBalanceSetting leaveBalanceSetting)
        {
            await _context.LeaveBalanceSettings.AddAsync(leaveBalanceSetting);
            await _context.SaveChangesAsync();
        }
        public async Task DeleteLeaveBalanceSettingAsync(Guid id)
        {
            var entity = await GetLeaveBalanceSettingByIdAsync(id);
            if (entity != null)
            {
                _context.LeaveBalanceSettings.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }
        public async Task<List<LeaveBalanceSetting>> GetAllLeaveBalanceSettingsAsync()
        {
            return await _context.LeaveBalanceSettings.Include(lbs => lbs.LeaveType).ToListAsync();
        }
        public async Task<LeaveBalanceSetting?> GetLeaveBalanceSettingByIdAsync(Guid id)
        {
            return await _context.LeaveBalanceSettings.Include(lbs => lbs.LeaveType).FirstOrDefaultAsync(lbs => lbs.Id == id);
        }
        public async Task<List<LeaveBalanceSetting>> GetActiveByFinancialYearAsync(string financialYear)
        {
            return await _context.LeaveBalanceSettings
                .Include(lbs => lbs.LeaveType)
                .Where(lbs => lbs.IsActive && lbs.FinancialYear == financialYear)
                .ToListAsync();
        }
        public async Task<List<string>> GetActiveFinancialYearsAsync()
        {
            return await _context.LeaveBalanceSettings
                .Where(lbs => lbs.IsActive)
                .Select(lbs => lbs.FinancialYear)
                .Distinct()
                .ToListAsync();
        }
        public async Task<bool> IsLeaveBalanceSettingExistAsync(Guid leaveTypeId, string financialYear, Guid? id)
        {
            return await _context.LeaveBalanceSettings.AnyAsync(lbs => lbs.LeaveTypeId == leaveTypeId && lbs.FinancialYear == financialYear && (id == null || lbs.Id != id));
        }
        public async Task UpdateLeaveBalanceSettingAsync(LeaveBalanceSetting leaveBalanceSetting)
        {
            _context.LeaveBalanceSettings.Update(leaveBalanceSetting);
            await _context.SaveChangesAsync();
        }
    }
}
