using HRMS.Models;
using HRMS.Models.Utils;

namespace HRMS.Services
{
    public interface IApprovalChainService
    {
        Task<List<ApprovalStepConfig>> DetermineApprovalChainAsync(Employee employee);
    }
}
