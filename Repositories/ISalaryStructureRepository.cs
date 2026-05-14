using HRMS.Models;

namespace HRMS.Repositories
{
    public interface ISalaryStructureRepository
    {
        Task<List<SalaryStructure>> GetByEmployeeId(Guid employeeId);
        Task<SalaryStructure?> GetById(Guid id);
        Task<SalaryStructure?> GetActiveByEmployeeId(Guid employeeId);
        Task Create(SalaryStructure salaryStructure);
        Task Update(SalaryStructure salaryStructure);
        Task Delete(Guid id);
    }
}
