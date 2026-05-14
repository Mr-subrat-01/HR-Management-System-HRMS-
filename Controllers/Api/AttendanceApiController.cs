using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceApiController : CommonDataController
    {
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly IEmployeeRepository _employeeRepository;
        public AttendanceApiController(
            IAttendanceRepository attendanceRepository,
            IEmployeeRepository employeeRepository)
        {
            _attendanceRepository = attendanceRepository;
            _employeeRepository = employeeRepository;
        }
        [Authorize]
        [HttpGet("today-status")]
        public async Task<IActionResult> GetTodayStatus()
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            await _attendanceRepository.EnsureAttendanceForRange(DateTime.Today, DateTime.Today, employee.Id);
            var attendance = await _attendanceRepository.GetTodayAttendance(employee.Id);
            var settings = await _attendanceRepository.GetActiveSettings();

            var response = new
            {
                hasCheckedIn = attendance?.CheckInTime != null,
                hasCheckedOut = attendance?.CheckOutTime != null,
                checkInTime = attendance?.CheckInTime,
                checkOutTime = attendance?.CheckOutTime,
                workDuration = attendance?.WorkDuration,
                status = attendance?.Status,
                attendanceId = attendance?.Id,
                shiftStartTime = settings.ShiftStartTime,
                shiftEndTime = settings.ShiftEndTime
            };

            return Ok(ApiResponse.Ok(response, "Today's attendance status"));
        }
        [Authorize]
        [HttpPost("check-in")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
        {
            try
            {
                var employee = await _employeeRepository.GetByUserId(CurrentUserId);
                if (employee == null)
                    return NotFound(ApiResponse.Error("Employee not found"));

                var attendance = await _attendanceRepository.CheckIn(
                    employee.Id,
                    DateTime.Now,
                    request.Location
                );

                return Ok(ApiResponse.Ok(new
                {
                    attendanceId = attendance.Id,
                    checkInTime = attendance.CheckInTime,
                    status = attendance.Status
                }, "Checked in successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        // Check Out
        [Authorize]
        [HttpPost("check-out")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest request)
        {
            try
            {
                var attendance = await _attendanceRepository.CheckOut(
                    request.AttendanceId,
                    DateTime.Now,
                    request.Location
                );

                return Ok(ApiResponse.Ok(new
                {
                    checkOutTime = attendance.CheckOutTime,
                    workDuration = attendance.WorkDuration,
                    status = attendance.Status
                }, "Checked out successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
        [Authorize]
        [HttpGet("my-history")]
        public async Task<IActionResult> GetMyHistory([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var effectiveFrom = fromDate ?? DateTime.Now.AddMonths(-1);
            var effectiveTo = toDate ?? DateTime.Now;
            await _attendanceRepository.EnsureAttendanceForRange(effectiveFrom, effectiveTo, employee.Id);

            var attendances = await _attendanceRepository.GetByEmployeeId(
                employee.Id,
                effectiveFrom,
                effectiveTo
            );

            var response = attendances.Select(a => new
            {
                id = a.Id,
                date = a.Date,
                checkInTime = a.CheckInTime,
                checkOutTime = a.CheckOutTime,
                workDuration = a.WorkDuration,
                status = a.Status,
                remarks = a.Remarks
            });

            return Ok(ApiResponse.Ok(response, "Attendance history retrieved"));
        }
        [Authorize(Roles = "HR Admin,HR Manager")]
        [HttpGet("all-attendance")]
        public async Task<IActionResult> GetAllAttendance([FromQuery] AttendancePaginationParams paginationParams)
        {
            if (!paginationParams.FromDate.HasValue)
            {
                paginationParams.FromDate = DateTime.Now.AddDays(-30);
            }

            if (!paginationParams.ToDate.HasValue)
            {
                paginationParams.ToDate = DateTime.Now;
            }

            await _attendanceRepository.EnsureAttendanceForRange(
                paginationParams.FromDate.Value,
                paginationParams.ToDate.Value);

            var result = await _attendanceRepository.GetPaginated(paginationParams);

            var response = result.Data.Select(a => new
            {
                id = a.Id,
                employeeId = a.EmployeeId,
                employeeName = a.Employee.Name,
                employeeEmail = a.Employee.Email,
                department = a.Employee.Department?.DepartmentName,
                designation = a.Employee.Designation?.DesignationName,
                date = a.Date,
                checkInTime = a.CheckInTime,
                checkOutTime = a.CheckOutTime,
                workDuration = a.WorkDuration,
                status = a.Status,
                remarks = a.Remarks
            }).ToList();

            var paginatedResponse = new PaginatedResult<object>
            {
                Data = response.Cast<object>().ToList(),
                TotalRecords = result.TotalRecords,
                TotalPages = result.TotalPages,
                CurrentPage = result.CurrentPage,
                PageSize = result.PageSize
            };

            return Ok(ApiResponse.Ok(paginatedResponse, "Attendance retrieved"));
        }
        [Authorize(Roles = "HR Admin,HR Manager")]
        [HttpPost("update-status")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusRequest request)
        {
            try
            {

                var attendance = await _attendanceRepository.GetById(request.AttendanceId);
                if (attendance == null)
                    return NotFound(ApiResponse.Error("Attendance record not found"));
                attendance.Status = request.Status;
                attendance.Remarks = request.Remarks;
                await _attendanceRepository.Update(attendance);
                return Ok(ApiResponse.Ok(null, "Status updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
    }
}
