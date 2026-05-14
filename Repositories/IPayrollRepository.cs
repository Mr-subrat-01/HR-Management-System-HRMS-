using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IPayrollRepository
    {
        Task<List<Payroll>> GetByMonthYear(int month, int year);
        Task<List<Payroll>> GetByEmployeeId(Guid employeeId);
        Task<Payroll?> GetById(Guid id);
        Task CreateRange(List<Payroll> payrolls);
        Task Update(Payroll payroll);
    }
}
