using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class HolidayRepository:IHolidayRepository
    {
        private readonly AppDbContext _context;
        public HolidayRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<List<Holiday>> GetAll()
        {
            return await _context.Holidays
                .Where(h => h.IsActive)
                .OrderBy(h => h.HolidayDate)
                .ToListAsync();
        }

        public async Task<List<Holiday>> GetUpcoming(int count = 10)
        {
            var today = DateTime.Today;
            return await _context.Holidays
                .Where(h => h.IsActive && h.HolidayDate >= today)
                .OrderBy(h => h.HolidayDate)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<Holiday>> GetByYear(int year)
        {
            var startDate = new DateTime(year, 1, 1);
            var endDate = new DateTime(year, 12, 31);

            return await _context.Holidays
                .Where(h => h.IsActive && h.HolidayDate >= startDate && h.HolidayDate <= endDate)
                .OrderBy(h => h.HolidayDate)
                .ToListAsync();
        }

        public async Task<Holiday?> GetById(Guid id)
        {
            return await _context.Holidays.FindAsync(id);
        }

        public async Task<Holiday?> GetByDate(DateTime date)
        {
            return await _context.Holidays
                .FirstOrDefaultAsync(h => h.IsActive && h.HolidayDate.Date == date.Date);
        }

        public async Task<bool> IsHoliday(DateTime date)
        {
            return await _context.Holidays
                .AnyAsync(h => h.IsActive && h.HolidayDate.Date == date.Date);
        }

        public async Task<Holiday> Create(Holiday holiday)
        {
            await _context.Holidays.AddAsync(holiday);
            await _context.SaveChangesAsync();
            return holiday;
        }

        public async Task<Holiday> Update(Holiday holiday)
        {
            _context.Holidays.Update(holiday);
            await _context.SaveChangesAsync();
            return holiday;
        }

        public async Task<bool> Delete(Guid id)
        {
            var holiday = await GetById(id);
            if (holiday == null) return false;

            holiday.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }
        public async Task<bool> ExistsByDate(DateTime date)
        {
            return await _context.Holidays.AnyAsync(h => h.IsActive && h.HolidayDate.Date == date.Date);
        }
        public async Task<List<DateTime>> GetExistingDates(List<DateTime> dates)
        {
            var dateList = dates.Select(d => d.Date).ToList();

            return await _context.Holidays
                .Where(h => h.IsActive && dateList.Contains(h.HolidayDate.Date))
                .Select(h => h.HolidayDate)
                .ToListAsync();
        }
        public async Task<List<DateTime>> GetActiveDatesInRange(DateTime fromDate, DateTime toDate)
        {
            var startDate = fromDate.Date;
            var endDate = toDate.Date;

            return await _context.Holidays
                .Where(h => h.IsActive && h.HolidayDate.Date >= startDate && h.HolidayDate.Date <= endDate)
                .Select(h => h.HolidayDate.Date)
                .ToListAsync();
        }
        public async Task<int> BulkInsert(List<Holiday> holidays)
        {
            var datesToCheck = holidays.Select(h => h.HolidayDate.Date).ToList();
            var existingDates = await GetExistingDates(datesToCheck);

            var newHolidays = holidays.Where(h => !existingDates.Contains(h.HolidayDate.Date)).ToList();

            if (newHolidays.Any())
            {
                await _context.Holidays.AddRangeAsync(newHolidays);
                return await _context.SaveChangesAsync();
            }
            return 0;
        }

        public async Task<bool> DeleteByYear(int year)
        {
            var holidays = await GetByYear(year);
            if (holidays.Any())
            {
                _context.Holidays.RemoveRange(holidays);
                await _context.SaveChangesAsync();
            }
            return true;
        }
        public async Task<(int newCount, int duplicateCount, List<DateTime> duplicateDates)> CheckDuplicates(List<Holiday> holidays)
        {
            var datesToCheck = holidays.Select(h => h.HolidayDate.Date).ToList();
            var existingDates = await GetExistingDates(datesToCheck);

            var duplicateCount = existingDates.Count;
            var newCount = holidays.Count - duplicateCount;

            return (newCount, duplicateCount, existingDates);
        }
    }
}
