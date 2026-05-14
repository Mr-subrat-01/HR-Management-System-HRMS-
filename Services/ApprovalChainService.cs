using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;

namespace HRMS.Services
{
    public class ApprovalChainService : IApprovalChainService
    {
        private readonly IEmployeeRepository _employeeRepository;

        public ApprovalChainService(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<List<ApprovalStepConfig>> DetermineApprovalChainAsync(Employee employee)
        {
            var approvalChain = new List<ApprovalStepConfig>();

            var employeeRole = employee.User?.Role?.Name;

            if (employeeRole == "HR Admin")
            {
                return approvalChain;
            }
            if (!employee.ReportingManagerId.HasValue)
            {
                throw new Exception("Reporting manager ID not found");
            }
            var reportingManager = await _employeeRepository.GetById(employee.ReportingManagerId.Value);
            if (reportingManager == null)
            {
                throw new Exception("Reporting manager not found");
            }
            var reportingManagerRole = reportingManager.User?.Role?.Name;
            if (reportingManagerRole == "HR Admin")
            {
                approvalChain.Add(new ApprovalStepConfig
                {
                    ApproverId = reportingManager.UserId,
                    ApproverRole = "HR Admin",
                    StepNumber = 1
                });
                return approvalChain;
            }

            if (reportingManagerRole == "HR Manager")
            {
                approvalChain.Add(new ApprovalStepConfig
                {
                    ApproverId = reportingManager.UserId,
                    ApproverRole = "HR Manager",
                    StepNumber = 1
                });
                return approvalChain;
            }

            if (reportingManagerRole == "Team Manager")
            {
                approvalChain.Add(new ApprovalStepConfig
                {
                    ApproverId = reportingManager.UserId,
                    ApproverRole = "Team Manager",
                    StepNumber = 1
                });

                if (reportingManager.ReportingManagerId.HasValue)
                {
                    var hrManager = await _employeeRepository.GetById(reportingManager.ReportingManagerId.Value);

                    if (hrManager != null && hrManager.User?.Role?.Name == "HR Manager")
                    {
                        approvalChain.Add(new ApprovalStepConfig
                        {
                            ApproverId = hrManager.UserId,
                            ApproverRole = "HR Manager",
                            StepNumber = 2
                        });
                    }
                }

                return approvalChain;
            }

            approvalChain.Add(new ApprovalStepConfig
            {
                ApproverId = reportingManager.UserId,
                ApproverRole = reportingManagerRole,
                StepNumber = 1
            });

            return approvalChain;
        }
    }
}
