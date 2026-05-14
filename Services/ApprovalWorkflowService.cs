using HRMS.Models;
using HRMS.Repositories;
using System.Text.Json;

namespace HRMS.Services
{
    public class ApprovalWorkflowService : IApprovalWorkflowService
    {
        private readonly IApprovalWorkflowRepository _workflowRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IApprovalChainService _approvalChainService;
        private readonly IDocumentUploadService _documentUploadService;
        private readonly ILeaveRepository _leaveRepository;
        private readonly ILeaveBalanceRepository _leaveBalanceRepository;
        private readonly ILeaveBalanceSettingRepository _leaveBalanceSettingRepository;
        private readonly IAttendanceRepository _attendanceRepository;

        public ApprovalWorkflowService(
            IApprovalWorkflowRepository workflowRepository,
            IEmployeeRepository employeeRepository,
            IApprovalChainService approvalChainService,
            IDocumentUploadService documentUploadService,
            ILeaveRepository leaveRepository,
            ILeaveBalanceRepository leaveBalanceRepository,
            ILeaveBalanceSettingRepository leaveBalanceSettingRepository,
            IAttendanceRepository attendanceRepository)
        {
            _workflowRepository = workflowRepository;
            _employeeRepository = employeeRepository;
            _approvalChainService = approvalChainService;
            _documentUploadService = documentUploadService;
            _leaveRepository = leaveRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
            _leaveBalanceSettingRepository = leaveBalanceSettingRepository;
            _attendanceRepository = attendanceRepository;
        }

        public async Task<ApprovalWorkflow> CreateProfileUpdateWorkflowAsync(
            Employee employee,
            ProfileUpdateRequest newData,
            IFormFileCollection files)
        {
            var approvalChain = await _approvalChainService.DetermineApprovalChainAsync(employee);

            var oldData = new
            {
                employee.Phone,
                employee.BankName,
                employee.BankAccountNumber,
                employee.PanNumber,
                employee.AadhaarNumber,
                employee.IFSC,
                Documents = new
                {
                    employee.AadhaarPath,
                    employee.PanPath,
                    employee.BankPassbookPath,
                    employee.PassportPath,
                    employee.DrivingLicensePath,
                    employee.EducationPath,
                    employee.ResumePath,
                    employee.OtherPath
                }
            };

            var tempDocPaths = await _documentUploadService.UploadDocumentsAsync(
                employee.Id,
                files,
                folderType: "temp"
            );

            var newDataJson = new
            {
                newData.Phone,
                newData.BankName,
                newData.BankAccountNumber,
                newData.PanNumber,
                newData.AadhaarNumber,
                newData.IFSC,
                Documents = tempDocPaths
            };

            var workflow = new ApprovalWorkflow
            {
                Id = Guid.NewGuid(),
                EntityType = "ProfileUpdate",
                EntityId = employee.Id,
                CurrentStatus = approvalChain.Count == 0 ? "Auto-Approved" : "Pending",
                CreatedDate = DateTime.Now,
                OldDataJson = JsonSerializer.Serialize(oldData),
                NewDataJson = JsonSerializer.Serialize(newDataJson),
                ApprovalSteps = new List<ApprovalStep>()
            };

            foreach (var stepConfig in approvalChain)
            {
                workflow.ApprovalSteps.Add(new ApprovalStep
                {
                    Id = Guid.NewGuid(),
                    WorkflowId = workflow.Id,
                    ApproverId = stepConfig.ApproverId,
                    StepNumber = stepConfig.StepNumber,
                    Status = "Pending",
                    Action = null,
                    ActionDate = null,
                    Remarks = null
                });
            }

            await _workflowRepository.CreateWorkflowAsync(workflow);

            if (workflow.CurrentStatus == "Auto-Approved")
            {
                await ApplyProfileChangesAsync(workflow);
                await _workflowRepository.UpdateWorkflowAsync(workflow);
            }

            return workflow;
        }

        public async Task<ApprovalWorkflow> CreateLeaveRequestWorkflowAsync(Employee employee, LeaveApplyRequest request)
        {
            var approvalChain = await _approvalChainService.DetermineApprovalChainAsync(employee);

            var totalDays = request.TotalDays.HasValue && request.TotalDays.Value > 0
                ? request.TotalDays.Value
                : (int)(request.ToDate.Date - request.FromDate.Date).TotalDays + 1;

            var leaveType = await _leaveRepository.GetLeaveTypeByIdAsync(request.LeaveTypeId);

            var newDataJson = new
            {
                LeaveTypeId = request.LeaveTypeId,
                LeaveTypeName = leaveType?.Name,
                LeaveTypeCode = leaveType?.Code,
                FromDate = request.FromDate.Date,
                ToDate = request.ToDate.Date,
                Reason = request.Reason ?? string.Empty,
                FinancialYear = request.FinancialYear,
                TotalDays = totalDays
            };

            var workflow = new ApprovalWorkflow
            {
                Id = Guid.NewGuid(),
                EntityType = "LeaveRequest",
                EntityId = employee.Id,
                CurrentStatus = approvalChain.Count == 0 ? "Auto-Approved" : "Pending",
                CreatedDate = DateTime.Now,
                OldDataJson = "{}",
                NewDataJson = JsonSerializer.Serialize(newDataJson),
                ApprovalSteps = new List<ApprovalStep>()
            };

            foreach (var stepConfig in approvalChain)
            {
                workflow.ApprovalSteps.Add(new ApprovalStep
                {
                    Id = Guid.NewGuid(),
                    WorkflowId = workflow.Id,
                    ApproverId = stepConfig.ApproverId,
                    StepNumber = stepConfig.StepNumber,
                    Status = "Pending",
                    Action = null,
                    ActionDate = null,
                    Remarks = null
                });
            }

            await _workflowRepository.CreateWorkflowAsync(workflow);

            var leave = new Leave
            {
                EmployeeId = employee.Id,
                LeaveTypeId = request.LeaveTypeId,
                FromDate = request.FromDate.Date,
                ToDate = request.ToDate.Date,
                TotalDays = totalDays,
                Reason = request.Reason ?? string.Empty,
                Status = approvalChain.Count == 0 ? "Approved" : "Pending",
                AppliedDate = DateTime.Now,
                CreatedAt = DateTime.Now,
                WorkflowId = workflow.Id
            };

            await _leaveRepository.AddLeaveAsync(leave);

            if (workflow.CurrentStatus == "Auto-Approved")
            {
                await ApplyLeaveChangesAsync(workflow);
                await _workflowRepository.UpdateWorkflowAsync(workflow);
            }

            return workflow;
        }

        public async Task<bool> ApproveStepAsync(Guid workflowId, Guid approverId, string remarks)
        {
            var workflow = await _workflowRepository.GetWorkflowByIdAsync(workflowId);

            if (workflow == null)
                return false;

            if (workflow.CurrentStatus == "Approved" || workflow.CurrentStatus == "Rejected")
                return false;

            var currentStep = workflow.ApprovalSteps
                .Where(s => s.Status == "Pending")
                .OrderBy(s => s.StepNumber)
                .FirstOrDefault(s => s.ApproverId == approverId);

            if (currentStep == null)
                return false;

            currentStep.Status = "Approved";
            currentStep.Action = "Approved";
            currentStep.ActionDate = DateTime.Now;
            currentStep.Remarks = remarks;

            var hasMorePendingSteps = workflow.ApprovalSteps
                .Any(s => s.StepNumber > currentStep.StepNumber && s.Status == "Pending");

            if (!hasMorePendingSteps)
            {
                workflow.CurrentStatus = "Approved";
                var applied = await ApplyWorkflowChangesAsync(workflow);
                if (!applied)
                {
                    return false;
                }
            }
            else
            {
                workflow.CurrentStatus = $"Pending Step {currentStep.StepNumber + 1}";
            }

            await _workflowRepository.UpdateWorkflowAsync(workflow);

            return true;
        }

        public async Task<bool> RejectStepAsync(Guid workflowId, Guid approverId, string remarks)
        {
            var workflow = await _workflowRepository.GetWorkflowByIdAsync(workflowId);

            if (workflow == null)
                return false;

            if (workflow.CurrentStatus == "Approved" || workflow.CurrentStatus == "Rejected")
                return false;

            var currentStep = workflow.ApprovalSteps
                .Where(s => s.Status == "Pending")
                .OrderBy(s => s.StepNumber)
                .FirstOrDefault(s => s.ApproverId == approverId);

            if (currentStep == null)
                return false;

            currentStep.Status = "Rejected";
            currentStep.Action = "Rejected";
            currentStep.ActionDate = DateTime.Now;
            currentStep.Remarks = remarks;

            workflow.CurrentStatus = "Rejected";

            foreach (var step in workflow.ApprovalSteps.Where(s => s.Status == "Pending"))
            {
                step.Status = "Cancelled";
            }

            await HandleWorkflowRejectionAsync(workflow);

            await _workflowRepository.UpdateWorkflowAsync(workflow);

            return true;
        }

        public async Task<ApprovalWorkflow> GetWorkflowByIdAsync(Guid workflowId)
        {
            return await _workflowRepository.GetWorkflowByIdAsync(workflowId);
        }

        public async Task<List<ApprovalWorkflow>> GetPendingApprovalsByApproverAsync(Guid approverId)
        {
            return await _workflowRepository.GetPendingApprovalsByApproverAsync(approverId);
        }

        public async Task<List<ApprovalWorkflow>> GetEmployeeWorkflowHistoryAsync(Guid employeeId)
        {
            return await _workflowRepository.GetWorkflowsByEmployeeIdAsync(employeeId);
        }

        private async Task<bool> ApplyWorkflowChangesAsync(ApprovalWorkflow workflow)
        {
            switch (workflow.EntityType)
            {
                case "ProfileUpdate":
                    await ApplyProfileChangesAsync(workflow);
                    return true;
                case "LeaveRequest":
                    return await ApplyLeaveChangesAsync(workflow);
                default:
                    return true;
            }
        }

        private async Task HandleWorkflowRejectionAsync(ApprovalWorkflow workflow)
        {
            if (workflow.EntityType == "ProfileUpdate")
            {
                await _documentUploadService.DeleteTempFolderAsync(workflow.EntityId);
                return;
            }

            if (workflow.EntityType == "LeaveRequest")
            {
                await ApplyLeaveRejectionAsync(workflow);
            }
        }

        private async Task ApplyProfileChangesAsync(ApprovalWorkflow workflow)
        {
            var employee = await _employeeRepository.GetById(workflow.EntityId);
            if (employee == null) return;

            var newData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(workflow.NewDataJson);

            employee.Phone = newData["Phone"].GetString();
            employee.BankName = newData["BankName"].GetString();
            employee.BankAccountNumber = newData["BankAccountNumber"].GetString();
            employee.PanNumber = newData["PanNumber"].GetString();
            employee.AadhaarNumber = newData["AadhaarNumber"].GetString();
            employee.IFSC = newData["IFSC"].GetString();

            if (newData.ContainsKey("Documents"))
            {
                var tempPaths = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    newData["Documents"].GetRawText()
                );

                if (tempPaths != null && tempPaths.Any())
                {
                    await _documentUploadService.MoveDocumentsFromTempToPermanentAsync(employee.Id, tempPaths);

                    var permanentPaths = tempPaths.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value.Replace("/temp/", "/employeedocs/")
                    );

                    await _documentUploadService.UpdateEmployeeDocumentPathsAsync(employee, permanentPaths);
                }
            }
            await _employeeRepository.Update(employee);
        }

        private async Task<bool> ApplyLeaveChangesAsync(ApprovalWorkflow workflow)
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(workflow.NewDataJson);
            if (data == null)
                return false;
            var financialYear = data.TryGetValue("FinancialYear", out var fyElement)
                ? fyElement.GetString() ?? string.Empty
                : string.Empty;
            var totalDays = data.TryGetValue("TotalDays", out var tdElement)
                ? tdElement.GetInt32()
                : 0;

            var leave = await _leaveRepository.GetLeaveByWorkflowIdAsync(workflow.Id);
            if (leave == null)
                return false;

            if (totalDays <= 0)
            {
                totalDays = leave.TotalDays > 0
                    ? leave.TotalDays
                    : (int)(leave.ToDate.Date - leave.FromDate.Date).TotalDays + 1;
            }

            leave.Status = "Approved";
            leave.TotalDays = totalDays;
            leave.UpdatedAt = DateTime.Now;
            await _leaveRepository.UpdateLeaveAsync(leave);

            await UpdateAttendanceForLeaveAsync(leave, "Leave");

            if (string.IsNullOrWhiteSpace(financialYear))
                return true;

            var balance = await _leaveBalanceRepository.GetByEmployeeLeaveTypeYearAsync(
                leave.EmployeeId,
                leave.LeaveTypeId,
                financialYear
            );

            if (balance == null)
            {
                var settings = await _leaveBalanceSettingRepository.GetActiveByFinancialYearAsync(financialYear);
                var setting = settings.FirstOrDefault(s => s.LeaveTypeId == leave.LeaveTypeId);
                if (setting == null)
                {
                    return true;
                }

                var opening = setting.DefaultAllocated;
                balance = new LeaveBalance
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = leave.EmployeeId,
                    LeaveTypeId = leave.LeaveTypeId,
                    FinancialYear = financialYear,
                    OpeningBalance = opening,
                    Used = totalDays,
                    RemainingDays = (decimal)Math.Max(0, opening - totalDays)
                };

                await _leaveBalanceRepository.AddLeaveBalanceAsync(balance);
                return true;
            }

            balance.Used += totalDays;
            balance.RemainingDays = (decimal)Math.Max(0, balance.OpeningBalance - balance.Used);
            await _leaveBalanceRepository.UpdateLeaveBalanceAsync(balance);

            return true;
        }

        private async Task ApplyLeaveRejectionAsync(ApprovalWorkflow workflow)
        {
            var leave = await _leaveRepository.GetLeaveByWorkflowIdAsync(workflow.Id);
            if (leave == null)
                return;

            leave.Status = "Rejected";
            leave.UpdatedAt = DateTime.Now;
            await _leaveRepository.UpdateLeaveAsync(leave);

            await UpdateAttendanceForLeaveAsync(leave, "Absent");
        }
        private async Task UpdateAttendanceForLeaveAsync(Leave leave, string targetStatus)
        {
            var fromDate = leave.FromDate.Date;
            var toDate = leave.ToDate.Date;
            if (fromDate > toDate)
            {
                return;
            }

            await _attendanceRepository.EnsureAttendanceForRange(fromDate, toDate, leave.EmployeeId);

            var attendances = await _attendanceRepository.GetByEmployeeId(leave.EmployeeId, fromDate, toDate);
            if (attendances.Count == 0)
            {
                return;
            }

            foreach (var attendance in attendances)
            {
                if (string.Equals(targetStatus, "Leave", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(attendance.Status, "Present", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }
                else if (string.Equals(targetStatus, "Absent", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.Equals(attendance.Status, "Leave", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                attendance.Status = targetStatus;
                if (string.Equals(targetStatus, "Leave", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(attendance.Remarks))
                    {
                        attendance.Remarks = "Leave approved";
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(attendance.Remarks) ||
                        string.Equals(attendance.Remarks, "Leave approved", StringComparison.OrdinalIgnoreCase))
                    {
                        attendance.Remarks = "Leave rejected";
                    }
                }
            }

            await _attendanceRepository.UpdateRange(attendances);
        }
        public async Task<bool> WorkflowExistsAsync(string entityType, Guid entityId)
        {
            return await _workflowRepository.WorkflowExistsAsync(entityType, entityId);
        }
    }
}
