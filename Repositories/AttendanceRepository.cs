using HRMS.Data;
using HRMS.Models;
using HRMS.Models.Utils;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly AppDbContext _context;

        public AttendanceRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<Attendance> CheckIn(Guid employeeId, DateTime checkInTime, string? location)
        {
            try
            {
                var date = checkInTime.Date;

                // Check if already checked in today
                var existing = await GetByEmployeeAndDate(employeeId, date);
                if (existing != null)
                {
                    if (existing.CheckInTime != null)
                    {
                        throw new Exception("Already checked in today");
                    }

                    existing.CheckInTime = checkInTime;
                    existing.CheckInLocation = location;
                    existing.Status = "Present";
                    existing.UpdatedOn = DateTime.Now;

                    _context.attendances.Update(existing);
                    await _context.SaveChangesAsync();

                    return existing;
                }

                var attendance = new Attendance
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employeeId,
                    Date = date,
                    CheckInTime = checkInTime,
                    CheckInLocation = location,
                    Status = "Present",
                    CreatedOn = DateTime.Now
                };

                await _context.attendances.AddAsync(attendance);
                await _context.SaveChangesAsync();

                return attendance;
            }catch(Exception)
            {
                throw;
            }
        }

        public async Task<Attendance> CheckOut(Guid attendanceId, DateTime checkOutTime, string? location)
        {
            try
            {
                var attendance = await GetById(attendanceId);
                if (attendance == null)
                {
                    throw new Exception("Attendance record not found");
                }

                if (attendance.CheckInTime == null)
                {
                    throw new Exception("Cannot check out without checking in");
                }

                if (attendance.CheckOutTime != null)
                {
                    throw new Exception("Already checked out");
                }

                attendance.CheckOutTime = checkOutTime;
                attendance.CheckOutLocation = location;
                attendance.WorkDuration = checkOutTime - attendance.CheckInTime.Value;
                attendance.UpdatedOn = DateTime.Now;

                _context.attendances.Update(attendance);
                await _context.SaveChangesAsync();

                return attendance;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<Attendance?> GetById(Guid id)
        {
            try
            {
                return await _context.attendances
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(a => a.Id == id);
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<Attendance?> GetTodayAttendance(Guid employeeId)
        {
            try
            {
                var today = DateTime.Now.Date;
                return await GetByEmployeeAndDate(employeeId, today);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<Attendance?> GetByEmployeeAndDate(Guid employeeId, DateTime date)
        {
            try
            {
                return await _context.attendances
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == date.Date);
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<List<Attendance>> GetByEmployeeId(Guid employeeId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var query = _context.attendances
                    .Where(a => a.EmployeeId == employeeId);

                if (fromDate.HasValue)
                {
                    query = query.Where(a => a.Date >= fromDate.Value.Date);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(a => a.Date <= toDate.Value.Date);
                }

                return await query
                    .OrderByDescending(a => a.Date)
                    .ToListAsync();
            }catch(Exception)
            {
                throw;
            }
        }

        public async Task<List<Attendance>> GetByDateRange(DateTime fromDate, DateTime toDate)
        {
            try
            {
                return await _context.attendances
                    .Include(a => a.Employee)
                    .Where(a => a.Date >= fromDate.Date && a.Date <= toDate.Date)
                    .OrderByDescending(a => a.Date)
                    .ThenBy(a => a.Employee.Name)
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Attendance>> GetAllByDate(DateTime date)
        {
            try
            {
                return await _context.attendances
                    .Include(a => a.Employee)
                    .Where(a => a.Date == date.Date)
                    .OrderBy(a => a.Employee.Name)
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw;
            }
        
        }
        public async Task Update(Attendance attendance)
        {
            try
            {
                attendance.UpdatedOn = DateTime.Now;
                _context.attendances.Update(attendance);
                await _context.SaveChangesAsync();
            }catch(Exception)
            {
                throw;
            }
        }
        public async Task UpdateRange(IEnumerable<Attendance> attendances)
        {
            try
            {
                var attendanceList = attendances.ToList();
                if (attendanceList.Count == 0)
                {
                    return;
                }

                foreach (var attendance in attendanceList)
                {
                    attendance.UpdatedOn = DateTime.Now;
                }

                _context.attendances.UpdateRange(attendanceList);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task Delete(Guid id)
        {
            try
            {
                var attendance = await GetById(id);
                if (attendance != null)
                {
                    _context.attendances.Remove(attendance);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<int> EnsureAttendanceForRange(DateTime fromDate, DateTime toDate, Guid? employeeId = null)
        {
            try
            {
                var startDate = fromDate.Date;
                var endDate = toDate.Date;
                if (endDate < startDate)
                {
                    return 0;
                }

                var employeeQuery = _context.employees
                    .Include(e => e.User)
                    .Where(e => e.User != null && e.User.IsActive);

                if (employeeId.HasValue && employeeId.Value != Guid.Empty)
                {
                    employeeQuery = employeeQuery.Where(e => e.Id == employeeId.Value);
                }

                var employeeIds = await employeeQuery
                    .Select(e => e.Id)
                    .ToListAsync();

                if (employeeIds.Count == 0)
                {
                    return 0;
                }

                var holidayDates = await _context.Holidays
                    .Where(h => h.IsActive && h.HolidayDate.Date >= startDate && h.HolidayDate.Date <= endDate)
                    .Select(h => h.HolidayDate.Date)
                    .ToListAsync();

                var holidaySet = new HashSet<DateTime>(holidayDates);
                var workingDates = new List<DateTime>();

                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    if (!holidaySet.Contains(date))
                    {
                        workingDates.Add(date);
                    }
                }

                return await EnsureAttendanceForEmployees(employeeIds, workingDates);
            }
            catch (Exception)
            {
                throw;
            }
        }

        private async Task<int> EnsureAttendanceForEmployees(IEnumerable<Guid> employeeIds, IReadOnlyCollection<DateTime> workingDates)
        {
            try
            {
                var employeeIdList = employeeIds.Distinct().ToList();
                if (employeeIdList.Count == 0 || workingDates.Count == 0)
                {
                    return 0;
                }

                var dateList = workingDates.Select(d => d.Date).Distinct().ToList();

                var existing = await _context.attendances
                    .Where(a => employeeIdList.Contains(a.EmployeeId) && dateList.Contains(a.Date))
                    .Select(a => new { a.EmployeeId, a.Date })
                    .ToListAsync();

                var existingSet = new HashSet<(Guid employeeId, DateTime date)>(
                    existing.Select(e => (e.EmployeeId, e.Date.Date))
                );

                var newAttendances = new List<Attendance>();

                foreach (var employeeId in employeeIdList)
                {
                    foreach (var date in dateList)
                    {
                        if (existingSet.Contains((employeeId, date.Date)))
                        {
                            continue;
                        }

                        newAttendances.Add(new Attendance
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = employeeId,
                            Date = date.Date,
                            Status = "Absent",
                            CreatedOn = DateTime.Now
                        });
                    }
                }

                if (newAttendances.Count == 0)
                {
                    return 0;
                }

                await _context.attendances.AddRangeAsync(newAttendances);
                await _context.SaveChangesAsync();

                return newAttendances.Count;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<AttendanceSettings?> GetActiveSettings()
        {
            var settings = await _context.attendanceSettings.FirstOrDefaultAsync();

            if (settings == null)
            {
                settings = new AttendanceSettings
                {
                    Id = Guid.NewGuid(),
                    ShiftStartTime = new TimeSpan(9, 0, 0),
                    ShiftEndTime = new TimeSpan(18, 0, 0),
                };

                await _context.attendanceSettings.AddAsync(settings);
                await _context.SaveChangesAsync();
            }

            return settings;
        }

        public async Task UpdateSettings(AttendanceSettings settings)
        {
            try
            {
                settings.UpdatedOn = DateTime.Now;
                _context.attendanceSettings.Update(settings);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<PaginatedResult<Attendance>> GetPaginated(AttendancePaginationParams paginationParams)
        {
            var query = _context.attendances
                .Include(a => a.Employee)
                    .ThenInclude(e => e.Department)
                .Include(a => a.Employee)
                    .ThenInclude(e => e.Designation)
                .AsNoTracking()
                .AsQueryable();

            if (paginationParams.FromDate.HasValue)
            {
                query = query.Where(a => a.Date >= paginationParams.FromDate.Value.Date);
            }

            if (paginationParams.ToDate.HasValue)
            {
                query = query.Where(a => a.Date <= paginationParams.ToDate.Value.Date);
            }

            if (!string.IsNullOrEmpty(paginationParams.Status) && paginationParams.Status != "All")
            {
                query = query.Where(a => a.Status == paginationParams.Status);
            }

            if (!string.IsNullOrWhiteSpace(paginationParams.SearchTerm))
            {
                var searchTerm = paginationParams.SearchTerm.ToLower();
                query = query.Where(a =>
                    a.Employee.Name.ToLower().Contains(searchTerm) ||
                    (a.Employee.Email != null && a.Employee.Email.ToLower().Contains(searchTerm))
                );
            }

            var totalRecords = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(totalRecords / (double)paginationParams.PageSize);

            var attendances = await query
                .OrderByDescending(a => a.Date)
                .ThenByDescending(a => a.CheckInTime)
                .ThenByDescending(a => a.CheckOutTime)
                .ThenBy(a => a.Employee.Name)
                .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
                .Take(paginationParams.PageSize)
                .ToListAsync();

            return new PaginatedResult<Attendance>
            {
                Data = attendances,
                TotalRecords = totalRecords,
                TotalPages = totalPages,
                CurrentPage = paginationParams.PageNumber,
                PageSize = paginationParams.PageSize
            };
        }
        public Task<int> GetPresentCount(Guid employeeId, DateTime fromDate, DateTime toDate)
        {
            throw new NotImplementedException();
        }

        public Task<int> GetAbsentCount(Guid employeeId, DateTime fromDate, DateTime toDate)
        {
            throw new NotImplementedException();
        }

        public Task<int> GetLateCount(Guid employeeId, DateTime fromDate, DateTime toDate)
        {
            throw new NotImplementedException();
        }

        public Task<Dictionary<string, int>> GetMonthlyStats(Guid employeeId, int year, int month)
        {
            throw new NotImplementedException();
        }
    }
}
