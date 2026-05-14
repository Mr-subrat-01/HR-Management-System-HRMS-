using HRMS.Models;
using HRMS.Models.Utils;

namespace HRMS.Repositories
{
    public interface IAttendanceRepository
    {
        // Check In/Out
        Task<Attendance> CheckIn(Guid employeeId, DateTime checkInTime, string? location);
        Task<Attendance> CheckOut(Guid attendanceId, DateTime checkOutTime, string? location);

        // Get
        Task<Attendance?> GetById(Guid id);
        Task<Attendance?> GetTodayAttendance(Guid employeeId);
        Task<Attendance?> GetByEmployeeAndDate(Guid employeeId, DateTime date);
        Task<List<Attendance>> GetByEmployeeId(Guid employeeId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<List<Attendance>> GetByDateRange(DateTime fromDate, DateTime toDate);
        Task<List<Attendance>> GetAllByDate(DateTime date);

        Task<PaginatedResult<Attendance>> GetPaginated(AttendancePaginationParams paginationParams);

        // Statistics
        Task<int> GetPresentCount(Guid employeeId, DateTime fromDate, DateTime toDate);
        Task<int> GetAbsentCount(Guid employeeId, DateTime fromDate, DateTime toDate);
        Task<int> GetLateCount(Guid employeeId, DateTime fromDate, DateTime toDate);
        Task<Dictionary<string, int>> GetMonthlyStats(Guid employeeId, int year, int month);

        // Update
        Task Update(Attendance attendance);
        Task UpdateRange(IEnumerable<Attendance> attendances);

        // Delete
        Task Delete(Guid id);

        // Settings
        Task<AttendanceSettings?> GetActiveSettings();
        Task UpdateSettings(AttendanceSettings settings);

        // Maintenance
        Task<int> EnsureAttendanceForRange(DateTime fromDate, DateTime toDate, Guid? employeeId = null);
    }
}
