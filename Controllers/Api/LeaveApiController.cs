using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using HRMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LeaveApiController : CommonDataController
    {
        private readonly ILeaveRepository _leaveRepository;
        private readonly ILeaveBalanceSettingRepository _leaveBalanceSettingRepository;
        private readonly ILeaveBalanceRepository _leaveBalanceRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IHolidayRepository _holidayRepository;
        private readonly IApprovalWorkflowService _approvalWorkflowService;
        private readonly INotificationRepository _notificationRepository;
        public LeaveApiController(
            ILeaveRepository leaveRepository,
            ILeaveBalanceSettingRepository leaveBalanceSettingRepository,
            ILeaveBalanceRepository leaveBalanceRepository,
            IEmployeeRepository employeeRepository,
            IHolidayRepository holidayRepository,
            IApprovalWorkflowService approvalWorkflowService,
            INotificationRepository notificationRepository)
        {
            _leaveRepository = leaveRepository;
            _leaveBalanceSettingRepository = leaveBalanceSettingRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
            _employeeRepository = employeeRepository;
            _holidayRepository = holidayRepository;
            _approvalWorkflowService = approvalWorkflowService;
            _notificationRepository = notificationRepository;
        }
        [HttpGet("leavetypes")]
        public async Task<IActionResult> GetLeaveTypes()
        {
            var leaveTypes = await _leaveRepository.GetAllLeaveTypesAsync();
            return Ok(ApiResponse.Ok(leaveTypes, message: "Leave types fetch successfully"));
        }
        [HttpGet("leavetypes/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetLeaveTypeById(Guid id)
        {
            var leaveType = await _leaveRepository.GetLeaveTypeByIdAsync(id);
            if (leaveType == null)
            {
                return BadRequest(ApiResponse.Error("Leave type not found"));
            }
            else
            {
                return Ok(ApiResponse.Ok(leaveType,"Leave type fetch successfully"));
            }
        }
        [HttpDelete("leavetypes/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> DeleteLeaveType(Guid id)
        {
            var leaveType = await _leaveRepository.GetLeaveTypeByIdAsync(id);
            if (leaveType == null)
            {
                return BadRequest(ApiResponse.Error("Leave type not exist"));
            }
            await _leaveRepository.DeleteLeaveTypeAsync(id);
            return Ok(ApiResponse.Ok(null,"Leave type deleted successfully"));
        }

        [HttpPost("leavetypes")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> AddLeaveType([FromBody]LeaveTypeRequest lt)
        {
            var isExist = await _leaveRepository.IsLeaveTypeExistAsync(lt.Code, lt.Name,null);
            if (isExist)
            {
                return BadRequest(ApiResponse.Error("Leave type already exist"));
            }
            var leaveType = new LeaveType
            {
                Code = lt.Code,
                Name = lt.Name,
                IsActive =lt.IsActive,
                IsCarryForward = lt.IsCarryForward,
                MaxCarryForward = lt.MaxCarryForward,
                IsPaid = lt.IsPaid
            };
            await _leaveRepository.AddLeaveTypeAsync(leaveType);
            return Ok(ApiResponse.Ok(null,"Leave type added successfully"));
        }

        [HttpPut("leavetypes/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> UpdateLeaveType(Guid id, [FromBody] LeaveTypeRequest leaveType)
        {
            var existingLeaveType = await _leaveRepository.GetLeaveTypeByIdAsync(id);
            if (existingLeaveType == null)
            {
                return BadRequest(ApiResponse.Error("Leave type not exist"));
            }
            var isExist = await _leaveRepository.IsLeaveTypeExistAsync(leaveType.Code, leaveType.Name, id);
            if (isExist)
            {
                return BadRequest(ApiResponse.Error("Leave type with this name or code already exist"));
            }
            existingLeaveType.Code = leaveType.Code;
            existingLeaveType.Name = leaveType.Name;
            existingLeaveType.IsCarryForward = leaveType.IsCarryForward;
            existingLeaveType.MaxCarryForward = leaveType.MaxCarryForward;
            existingLeaveType.IsPaid = leaveType.IsPaid;
            existingLeaveType.IsActive = leaveType.IsActive;
            await _leaveRepository.UpdateLeaveTypeAsync(existingLeaveType);
            return Ok(ApiResponse.Ok(null, "Leave type updated successfully"));
        }

        [HttpPost("leave-settings")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> AddLeaveBalanceSetting([FromBody]LeaveBalanceSettingsRequest request)
        {
            try
            {
                bool checkSettingsExist = await _leaveBalanceSettingRepository.IsLeaveBalanceSettingExistAsync(request.LeaveTypeId, request.FinancialYear, null);
                if (checkSettingsExist)
                {
                    return BadRequest(ApiResponse.Error("This is already exist"));
                }
                var settings = new LeaveBalanceSetting
                {
                    LeaveTypeId = request.LeaveTypeId,
                    FinancialYear = request.FinancialYear,
                    DefaultAllocated = request.DefaultAllocated,
                    IsActive = request.IsActive
                };
                await _leaveBalanceSettingRepository.AddLeaveBalanceSettingAsync(settings);
                return Ok(ApiResponse.Ok(null,"Leave balance settings added successfully"));
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpGet("leave-settings")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetAllLeaveBalanceSettings()
        {
            try
            {
                var res = await _leaveBalanceSettingRepository.GetAllLeaveBalanceSettingsAsync();
                return Ok(ApiResponse.Ok(res,"Leave balance settings fetched successfully"));
            }catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpPut("leave-settings/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> UpdateLeaveBalanceSettings(Guid id,[FromBody]LeaveBalanceSettingsRequest request)
        {
            try
            {
                var entity = await _leaveBalanceSettingRepository.GetLeaveBalanceSettingByIdAsync(id);

                if (entity == null)
                    return BadRequest(ApiResponse.Error("Invalid leave setting id"));

                bool isExistData =await _leaveBalanceSettingRepository.IsLeaveBalanceSettingExistAsync(request.LeaveTypeId,request.FinancialYear,id);

                if (isExistData)
                    return BadRequest(ApiResponse.Error("This data already exist!!"));
                entity.LeaveTypeId = request.LeaveTypeId;
                entity.FinancialYear = request.FinancialYear;
                entity.DefaultAllocated = request.DefaultAllocated;
                entity.IsActive = request.IsActive;

                await _leaveBalanceSettingRepository.UpdateLeaveBalanceSettingAsync(entity);

                return Ok(ApiResponse.Ok(null, "Leave setting updated successfully"));
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpDelete("leave-settings/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> DeleteLeaveSettings(Guid id)
        {
            try
            {
                var isValidId = await _leaveBalanceSettingRepository.GetLeaveBalanceSettingByIdAsync(id);
                if(isValidId != null)
                {
                    await _leaveBalanceSettingRepository.DeleteLeaveBalanceSettingAsync(id);
                    return Ok(ApiResponse.Ok(null,"Leave settings deleted successfully"));
                }
                else
                {
                    return BadRequest(ApiResponse.Error("Invalid leave setting id"));
                }
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        [HttpGet("leave-settings/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetLeaveSettingsById(Guid id)
        {
            try
            {
                var res = await _leaveBalanceSettingRepository.GetLeaveBalanceSettingByIdAsync(id);
                if (res != null)
                {
                    return Ok(ApiResponse.Ok(res));
                }
                else
                {
                    return BadRequest(ApiResponse.Error("Invalid leave setting id"));
                }
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpPost("apply")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyLeave([FromBody] LeaveApplyRequest request)
        {
            if (CurrentUserRole == RoleNames.HrAdmin)
            {
                return Forbid();
            }

            if (request.LeaveTypeId == Guid.Empty)
            {
                return BadRequest(ApiResponse.Error("Leave type is required"));
            }

            if (string.IsNullOrWhiteSpace(request.FinancialYear))
            {
                return BadRequest(ApiResponse.Error("Financial year is required"));
            }

            if (request.FromDate == default || request.ToDate == default)
            {
                return BadRequest(ApiResponse.Error("From date and To date are required"));
            }

            var fromDate = request.FromDate.Date;
            var toDate = request.ToDate.Date;
            if (fromDate > toDate)
            {
                return BadRequest(ApiResponse.Error("From date cannot be after To date"));
            }

            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var leaveType = await _leaveRepository.GetLeaveTypeByIdAsync(request.LeaveTypeId);
            if (leaveType == null || !leaveType.IsActive)
            {
                return BadRequest(ApiResponse.Error("Invalid leave type"));
            }

            var totalDays = (int)(toDate - fromDate).TotalDays + 1;
            var holidayDates = await _holidayRepository.GetActiveDatesInRange(fromDate, toDate);
            if (holidayDates.Count > 0)
            {
                totalDays -= holidayDates.Select(d => d.Date).Distinct().Count();
            }

            if (totalDays <= 0)
            {
                return BadRequest(ApiResponse.Error("Invalid leave duration"));
            }

            request.TotalDays = totalDays;
            var remaining = await GetRemainingDays(employee.Id, request.LeaveTypeId, request.FinancialYear);
            if (!remaining.HasValue)
            {
                return BadRequest(ApiResponse.Error("Leave balance is not configured for the selected year"));
            }
            if (remaining.Value < totalDays)
            {
                return BadRequest(ApiResponse.Error("Insufficient leave balance"));
            }

            try
            {
                var workflow = await _approvalWorkflowService.CreateLeaveRequestWorkflowAsync(employee, request);

                var step1Approver = workflow.ApprovalSteps.FirstOrDefault(s => s.StepNumber == 1);
                if (step1Approver != null)
                {
                    await _notificationRepository.Create(new Notification
                    {
                        ToUserId = step1Approver.ApproverId,
                        Message = $"{employee.Name} has submitted a leave request for your approval.",
                        RelatedEntity = "LeaveRequest",
                        RelatedEntityId = workflow.Id,
                        CreatedOn = DateTime.Now
                    });
                }

                return Ok(ApiResponse.Ok(new { workflowId = workflow.Id }, "Leave request submitted for approval"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpGet("my-history")]
        public async Task<IActionResult> GetMyLeaveHistory([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string? status)
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var leaves = await _leaveRepository.GetByEmployeeId(employee.Id, fromDate, toDate, status);

            var response = leaves.Select(l => new
            {
                id = l.Id,
                leaveTypeId = l.LeaveTypeId,
                leaveTypeName = l.LeaveType?.Name,
                leaveTypeCode = l.LeaveType?.Code,
                fromDate = l.FromDate,
                toDate = l.ToDate,
                appliedDate = l.AppliedDate == default ? l.CreatedAt : l.AppliedDate,
                status = l.Status,
                reason = l.Reason,
                totalDays = l.TotalDays > 0
                    ? l.TotalDays
                    : (int)(l.ToDate.Date - l.FromDate.Date).TotalDays + 1
            });

            return Ok(ApiResponse.Ok(response, "Leave history retrieved"));
        }

        private async Task<decimal?> GetRemainingDays(Guid employeeId, Guid leaveTypeId, string financialYear)
        {
            var balance = await _leaveBalanceRepository.GetByEmployeeLeaveTypeYearAsync(employeeId, leaveTypeId, financialYear);
            if (balance != null)
            {
                return balance.RemainingDays;
            }

            var settings = await _leaveBalanceSettingRepository.GetActiveByFinancialYearAsync(financialYear);
            var setting = settings.FirstOrDefault(s => s.LeaveTypeId == leaveTypeId);
            if (setting == null)
            {
                return null;
            }

            return setting.DefaultAllocated;
        }

        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        [HttpGet("all-history")]
        public async Task<IActionResult> GetAllLeaveHistory([FromQuery] LeavePaginationParams paginationParams)
        {
            if (!paginationParams.FromDate.HasValue)
            {
                paginationParams.FromDate = DateTime.Now.AddDays(-30);
            }

            if (!paginationParams.ToDate.HasValue)
            {
                paginationParams.ToDate = DateTime.Now;
            }

            var result = await _leaveRepository.GetPaginated(paginationParams);

            var response = result.Data.Select(l => new
            {
                id = l.Id,
                employeeId = l.EmployeeId,
                employeeName = l.Employee?.Name,
                employeeEmail = l.Employee?.Email,
                department = l.Employee?.Department?.DepartmentName,
                designation = l.Employee?.Designation?.DesignationName,
                leaveTypeName = l.LeaveType?.Name,
                leaveTypeCode = l.LeaveType?.Code,
                fromDate = l.FromDate,
                toDate = l.ToDate,
                appliedDate = l.AppliedDate == default ? l.CreatedAt : l.AppliedDate,
                status = l.Status,
                reason = l.Reason,
                totalDays = l.TotalDays > 0
                    ? l.TotalDays
                    : (int)(l.ToDate.Date - l.FromDate.Date).TotalDays + 1
            }).ToList();

            var paginatedResponse = new PaginatedResult<object>
            {
                Data = response.Cast<object>().ToList(),
                TotalRecords = result.TotalRecords,
                TotalPages = result.TotalPages,
                CurrentPage = result.CurrentPage,
                PageSize = result.PageSize
            };

            return Ok(ApiResponse.Ok(paginatedResponse, "Leave history retrieved"));
        }
    }
}
