using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using HRMS.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HRMS.Controllers.Api
{
    public class AccountApiController : CommonDataController
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDocumentUploadService _documentUploadService;
        private readonly IApprovalWorkflowService _approvalWorkflowService;
        private readonly INotificationRepository _notificationRepository;

        public AccountApiController(IAccountRepository accountRepository,IEmployeeRepository employeeRepository,IDocumentUploadService documentUploadService,IApprovalWorkflowService approvalWorkflowService,INotificationRepository notificationRepository)
        {
            _accountRepository = accountRepository;
            _employeeRepository = employeeRepository;
            _documentUploadService = documentUploadService;
            _approvalWorkflowService = approvalWorkflowService;
            _notificationRepository = notificationRepository;
        }
        [HttpPost("login")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login([FromBody]LoginRequest request)
        {
            var user = await _accountRepository.GetUserByUsernameAsync(request.Username);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
            {
               return Unauthorized(ApiResponse.Error("Invalid username or password."));
            }
            if(user.Role == null || !user.Role.IsActive)
            {
               return StatusCode(403, ApiResponse.Error("Your role is inactive. Please contact administrator."));
            }
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.Name)
            };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), new AuthenticationProperties
            {
                IsPersistent = request.RememberMe
            });
            await _accountRepository.UpdateLastLoginAsync(user.Id);
            string url = "/Dashboard/Index";
            return Ok(ApiResponse.Ok(new { url }, "Login successful"));
        }

        [Authorize]
        [HttpGet("get-profile")]
        public async Task<IActionResult> GetProfile()
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);

            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var response = new
            {
                id = employee.Id.ToString(),
                name = employee.Name,
                email = employee.Email,
                phone = employee.Phone,
                departmentName = employee.Department.DepartmentName,
                designationName = employee.Designation.DesignationName,
                joiningDate = employee.JoiningDate,
                employmentType = employee.EmploymentType,
                status = employee.Status,
                reportingManagerName = employee.ReportingManager?.Name,
                bankName = employee.BankName,
                bankAccountNumber = employee.BankAccountNumber,
                panNumber = employee.PanNumber,
                aadhaarNumber = employee.AadhaarNumber,
                ifsc= employee.IFSC,
                documents = new
                {
                    aadhaar = employee.AadhaarPath,
                    pan = employee.PanPath,
                    bankPassbook = employee.BankPassbookPath,
                    passport = employee.PassportPath,
                    drivingLicense = employee.DrivingLicensePath,
                    education = employee.EducationPath,
                    resume = employee.ResumePath,
                    other = employee.OtherPath
                },
                appointmentLetterPath = employee.AppointmentLetterPath
            };

            return Ok(ApiResponse.Ok(response, "Profile loaded successfully"));
        }

        [Authorize]
        [HttpPost("update-profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([FromForm] ProfileUpdateRequest request)
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);

            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));
            bool existWorkflow = await _approvalWorkflowService.WorkflowExistsAsync("ProfileUpdate", employee.Id);
            if(existWorkflow)
                return BadRequest(ApiResponse.Error("There is already a pending profile update request."));

            if (CurrentUserRole == "HR Admin")
            {
                employee.Phone = request.Phone;
                employee.BankName = request.BankName;
                employee.BankAccountNumber = request.BankAccountNumber;
                employee.PanNumber = request.PanNumber;
                employee.AadhaarNumber = request.AadhaarNumber;
                employee.IFSC = request.IFSC;

                var uploadedDocs = await _documentUploadService.UploadDocumentsAsync(employee.Id, Request.Form.Files);
                await _documentUploadService.UpdateEmployeeDocumentPathsAsync(employee, uploadedDocs);

                await _employeeRepository.Update(employee);

                return Ok(ApiResponse.Ok(null, "Profile updated successfully"));
            }

            try
            {
                var workflow = await _approvalWorkflowService.CreateProfileUpdateWorkflowAsync(
                    employee,
                    request,
                    Request.Form.Files
                );
                //if (workflow.CurrentStatus == "Auto-Approved")
                //{
                //    return Ok(ApiResponse.Ok(null, "Profile updated successfully (auto-approved)"));
                //}
                var step1Approver = workflow.ApprovalSteps.FirstOrDefault(s => s.StepNumber == 1);
                if (step1Approver != null)
                {
                    await _notificationRepository.Create(new Notification
                    {
                        ToUserId = step1Approver.ApproverId,
                        Message = $"{employee.Name} has submitted a profile update request for your approval.",
                        RelatedEntity = "ProfileUpdate",
                        RelatedEntityId = workflow.Id,
                        CreatedOn = DateTime.Now
                    });
                }
                return Ok(ApiResponse.Ok(new
                {
                    workflowId = workflow.Id,
                    approvalSteps = workflow.ApprovalSteps.Count,
                    currentStatus = workflow.CurrentStatus
                }, "Profile update submitted for approval"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [Authorize(Roles = "HR Admin,HR Manager,Team Manager")]
        [HttpPost("approve-profile-update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveProfileUpdate(Guid workflowId, string remarks)
        {
            var result = await _approvalWorkflowService.ApproveStepAsync(workflowId, CurrentUserId, remarks);
            if (!result)
                return BadRequest(ApiResponse.Error("Cannot approve this request"));
            var workflow = await _approvalWorkflowService.GetWorkflowByIdAsync(workflowId);
            var employee = await _employeeRepository.GetById(workflow.EntityId);
            var nextPendingStep = workflow.ApprovalSteps
                .Where(s => s.Status == "Pending")
                .OrderBy(s => s.StepNumber)
                .FirstOrDefault();

            if (nextPendingStep != null)
            {
                var message = workflow.EntityType == "LeaveRequest"
                    ? $"{employee.Name}'s leave request is pending your approval."
                    : $"{employee.Name}'s profile update request is pending your approval.";

                await _notificationRepository.Create(new Notification
                {
                    ToUserId = nextPendingStep.ApproverId,
                    Message = message,
                    RelatedEntity = workflow.EntityType,
                    RelatedEntityId = workflowId,
                    CreatedOn = DateTime.Now
                });
            }
            else if (workflow.CurrentStatus == "Approved")
            {
                var message = workflow.EntityType == "LeaveRequest"
                    ? $"Your leave request has been approved. Remarks: {remarks}"
                    : $"Your profile update request has been approved. Remarks: {remarks}";

                await _notificationRepository.Create(new Notification
                {
                    ToUserId = employee.UserId,
                    Message = message,
                    RelatedEntity = workflow.EntityType,
                    RelatedEntityId = workflowId,
                    CreatedOn = DateTime.Now
                });
            }
            var successMessage = workflow.EntityType == "LeaveRequest"
                ? "Leave request approved successfully"
                : "Profile update approved successfully";
            return Ok(ApiResponse.Ok(null, successMessage));
        }

        [Authorize(Roles = "HR Admin,HR Manager,Team Manager")]
        [HttpPost("reject-profile-update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectProfileUpdate(Guid workflowId, string remarks)
        {
            var result = await _approvalWorkflowService.RejectStepAsync(workflowId, CurrentUserId, remarks);
            if (!result)
                return BadRequest(ApiResponse.Error("Cannot reject this request"));
            var workflow = await _approvalWorkflowService.GetWorkflowByIdAsync(workflowId);
            var employee = await _employeeRepository.GetById(workflow.EntityId);
            var message = workflow.EntityType == "LeaveRequest"
                ? $"Your leave request has been rejected. Remarks: {remarks}"
                : $"Your profile update request has been rejected. Remarks: {remarks}";
            await _notificationRepository.Create(new Notification
            {
                ToUserId = employee.UserId,
                Message = message,
                RelatedEntity = workflow.EntityType,
                RelatedEntityId = workflowId,
                CreatedOn = DateTime.Now
            });
            var rejectMessage = workflow.EntityType == "LeaveRequest"
                ? "Leave request rejected"
                : "Profile update rejected";
            return Ok(ApiResponse.Ok(null, rejectMessage));
        }

        [Authorize(Roles = "HR Admin,HR Manager,Team Manager")]
        [HttpGet("pending-profile-approvals")]
        public async Task<IActionResult> GetPendingProfileApprovals()
        {
            var pendingApprovals = await _approvalWorkflowService.GetPendingApprovalsByApproverAsync(CurrentUserId);

            var response = pendingApprovals.Select(w => new
            {
                workflowId = w.Id,
                employeeId = w.EntityId,
                entityType = w.EntityType,
                currentStatus = w.CurrentStatus,
                createdDate = w.CreatedDate,
                oldData = w.OldDataJson,
                newData = w.NewDataJson,
                currentStep = w.ApprovalSteps.FirstOrDefault(s => s.Status == "Pending")?.StepNumber
            });

            return Ok(ApiResponse.Ok(response, "Pending approvals retrieved"));
        }

        [Authorize]
        [HttpGet("my-workflow-history")]
        public async Task<IActionResult> GetMyWorkflowHistory()
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);

            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var workflows = await _approvalWorkflowService.GetEmployeeWorkflowHistoryAsync(employee.Id);

            var response = workflows.Select(w => new
            {
                workflowId = w.Id,
                entityType = w.EntityType,
                currentStatus = w.CurrentStatus,
                createdDate = w.CreatedDate,
                approvalSteps = w.ApprovalSteps.Select(s => new
                {
                    stepNumber = s.StepNumber,
                    status = s.Status,
                    action = s.Action,
                    actionDate = s.ActionDate,
                    remarks = s.Remarks
                })
            });

            return Ok(ApiResponse.Ok(response, "Workflow history retrieved"));
        }
        [Authorize]
        [HttpGet("workflow-details")]
        public async Task<IActionResult> GetWorkflowDetails(Guid workflowId)
        {
            var workflow = await _approvalWorkflowService.GetWorkflowByIdAsync(workflowId);
            if (workflow == null)
                return NotFound(ApiResponse.Error("Workflow not found"));
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            var isOwner = workflow.EntityId == employee.Id;
            var isApprover = workflow.ApprovalSteps.Any(s => s.ApproverId == CurrentUserId);
            var isManager = CurrentUserRole == "HR Admin" || CurrentUserRole == "HR Manager";
            if (!isOwner && !isApprover && !isManager)
            {
                return Forbid();
            }
            var requestEmployee = await _employeeRepository.GetById(workflow.EntityId);

            var response = new
            {
                workflowId = workflow.Id,
                entityType = workflow.EntityType,
                currentStatus = workflow.CurrentStatus,
                createdDate = workflow.CreatedDate,
                employeeName = requestEmployee?.Name,
                employeeEmail = requestEmployee?.Email,
                oldDataJson = workflow.OldDataJson,
                newDataJson = workflow.NewDataJson,
                approvalSteps = workflow.ApprovalSteps.Select(s => new
                {
                    stepNumber = s.StepNumber,
                    approverId = s.ApproverId,
                    approverName = s.Approver?.Username,
                    status = s.Status,
                    action = s.Action,
                    actionDate = s.ActionDate,
                    remarks = s.Remarks
                }).OrderBy(s => s.stepNumber)
            };

            return Ok(ApiResponse.Ok(response, "Workflow details retrieved"));
        }
    }
}
