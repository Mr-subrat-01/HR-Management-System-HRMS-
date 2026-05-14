using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IHolidayRepository
    {
        Task<List<Holiday>> GetAll();
        Task<List<Holiday>> GetUpcoming(int count = 10);
        Task<List<Holiday>> GetByYear(int year);
        Task<Holiday?> GetById(Guid id);
        Task<Holiday?> GetByDate(DateTime date);
        Task<bool> IsHoliday(DateTime date);
        Task<Holiday> Create(Holiday holiday);
        Task<Holiday> Update(Holiday holiday);
        Task<bool> Delete(Guid id);
        Task<int> BulkInsert(List<Holiday> holidays);
        Task<bool> DeleteByYear(int year);
        Task<bool> ExistsByDate(DateTime date);
        Task<List<DateTime>> GetExistingDates(List<DateTime> dates);
        Task<List<DateTime>> GetActiveDatesInRange(DateTime fromDate, DateTime toDate);
        Task<(int newCount, int duplicateCount, List<DateTime> duplicateDates)> CheckDuplicates(List<Holiday> holidays);
    }
}
