using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PayrollApiController : CommonDataController
    {
        private const decimal PfRate = 0.12m;
        private const decimal PfWageCap = 15000m;
        private const decimal EsiRate = 0.0075m;
        private const decimal EsiThreshold = 21000m;

        private const string StatusDraft = "Draft";
        private const string StatusProcessed = "Processed";
        private const string StatusLocked = "Locked";

        private readonly IPayrollRepository _payrollRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly ISalaryStructureRepository _salaryStructureRepository;
        private readonly IHolidayRepository _holidayRepository;
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly ILeaveRepository _leaveRepository;

        public PayrollApiController(
            IPayrollRepository payrollRepository,
            IEmployeeRepository employeeRepository,
            ISalaryStructureRepository salaryStructureRepository,
            IHolidayRepository holidayRepository,
            IAttendanceRepository attendanceRepository,
            ILeaveRepository leaveRepository)
        {
            _payrollRepository = payrollRepository;
            _employeeRepository = employeeRepository;
            _salaryStructureRepository = salaryStructureRepository;
            _holidayRepository = holidayRepository;
            _attendanceRepository = attendanceRepository;
            _leaveRepository = leaveRepository;
        }

        [HttpPost("run")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> RunPayroll([FromBody] PayrollRunRequest request)
        {
            if (request.PayrollMonth < 1 || request.PayrollMonth > 12)
            {
                return BadRequest(ApiResponse.Error("Invalid payroll month"));
            }

            if (request.PayrollYear <= 0)
            {
                return BadRequest(ApiResponse.Error("Invalid payroll year"));
            }

            if ((request.DefaultProfessionalTax.HasValue && request.DefaultProfessionalTax.Value < 0) ||
                (request.DefaultOtherDeductions.HasValue && request.DefaultOtherDeductions.Value < 0))
            {
                return BadRequest(ApiResponse.Error("Default deductions cannot be negative"));
            }

            request.EmployeeOverrides ??= new List<PayrollEmployeeOverride>();

            if (request.EmployeeOverrides.Any(o => o.EmployeeId == Guid.Empty))
            {
                return BadRequest(ApiResponse.Error("Employee overrides contain invalid employee IDs"));
            }

            if (request.EmployeeOverrides.Any(o =>
                (o.LOPDays ?? 0) < 0 ||
                (o.ProfessionalTax ?? 0) < 0 ||
                (o.OtherDeductions ?? 0) < 0))
            {
                return BadRequest(ApiResponse.Error("Employee overrides contain negative values"));
            }

            var employees = await _employeeRepository.GetAll();
            var activeEmployees = employees
                .Where(e => e.User?.IsActive == true)
                .ToList();

            var existingPayrolls = await _payrollRepository.GetByMonthYear(request.PayrollMonth, request.PayrollYear);
            var existingEmployeeIds = existingPayrolls
                .Select(p => p.EmployeeId)
                .ToHashSet();

            var overrides = request.EmployeeOverrides
                .GroupBy(o => o.EmployeeId)
                .ToDictionary(g => g.Key, g => g.Last());

            var daysInMonth = DateTime.DaysInMonth(request.PayrollYear, request.PayrollMonth);
            var monthStart = new DateTime(request.PayrollYear, request.PayrollMonth, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var holidayDates = await _holidayRepository.GetActiveDatesInRange(monthStart, monthEnd);
            var holidayDateSet = new HashSet<DateTime>(holidayDates.Select(d => d.Date));
            var totalWorkingDays = Math.Max(0, daysInMonth - holidayDateSet.Count);

            await _attendanceRepository.EnsureAttendanceForRange(monthStart, monthEnd);

            var payrolls = new List<Payroll>();
            var skipped = new List<object>();

            foreach (var employee in activeEmployees)
            {
                if (existingEmployeeIds.Contains(employee.Id))
                {
                    skipped.Add(new { employeeId = employee.Id, reason = "Payroll already exists" });
                    continue;
                }

                var salary = await _salaryStructureRepository.GetActiveByEmployeeId(employee.Id);
                if (salary == null)
                {
                    skipped.Add(new { employeeId = employee.Id, reason = "No active salary structure" });
                    continue;
                }

                overrides.TryGetValue(employee.Id, out var employeeOverride);

                var gross = salary.Basic + salary.HRA + salary.DA + salary.OtherAllowance;
                var pf = PfRate * Math.Min(salary.Basic, PfWageCap);
                var esi = gross <= EsiThreshold ? EsiRate * gross : 0m;
                var professionalTax = employeeOverride?.ProfessionalTax ?? request.DefaultProfessionalTax ?? 0m;
                var otherDeductions = employeeOverride?.OtherDeductions ?? request.DefaultOtherDeductions ?? 0m;
                decimal? lopDays = employeeOverride?.LOPDays;
                if (!lopDays.HasValue)
                {
                    var attendances = await _attendanceRepository.GetByEmployeeId(employee.Id, monthStart, monthEnd);
                    var absentCount = attendances.Count(a => a.Status == "Absent");
                    var halfDayCount = attendances.Count(a => a.Status == "HalfDay");
                    var attendanceLopDays = absentCount + (halfDayCount * 0.5m);
                    var unpaidLeaveDays = await CalculateUnpaidLeaveDays(employee.Id, monthStart, monthEnd, holidayDateSet);
                    lopDays = attendanceLopDays + unpaidLeaveDays;
                }
                var lopDaysValue = lopDays ?? 0m;
                var lop = 0m;

                if (lopDaysValue > 0 && totalWorkingDays > 0)
                {
                    var dailyGross = gross / totalWorkingDays;
                    lop = dailyGross * lopDaysValue;
                }
                if (lop >= gross)
                {
                    lop = gross;
                    pf = 0;
                    esi = 0;
                }
                var totalDeductions = pf + esi + professionalTax + lop + otherDeductions;
                var netSalary = Math.Max(0, gross - totalDeductions);
                payrolls.Add(new Payroll
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employee.Id,
                    PayrollMonth = request.PayrollMonth,
                    PayrollYear = request.PayrollYear,
                    Basic = Round2(salary.Basic),
                    HRA = Round2(salary.HRA),
                    DA = Round2(salary.DA),
                    OtherAllowance = Round2(salary.OtherAllowance),
                    GrossSalary = Round2(gross),
                    PF = Round2(pf),
                    ESI = Round2(esi),
                    ProfessionalTax = Round2(professionalTax),
                    LOP = Round2(lop),
                    LOPDays = Round2(lopDaysValue),
                    TotalWorkingDays = totalWorkingDays,
                    OtherDeductions = Round2(otherDeductions),
                    TotalDeductions = Round2(totalDeductions),
                    NetSalary = Round2(netSalary),
                    Status = StatusDraft,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _payrollRepository.CreateRange(payrolls);

            var response = new
            {
                created = payrolls.Count,
                skipped = skipped.Count,
                skippedDetails = skipped
            };

            return Ok(ApiResponse.Ok(response, "Payroll generated successfully"));
        }

        [HttpGet("by-month")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetByMonth([FromQuery] int month, [FromQuery] int year)
        {
            if (month < 1 || month > 12)
            {
                return BadRequest(ApiResponse.Error("Invalid payroll month"));
            }

            if (year <= 0)
            {
                return BadRequest(ApiResponse.Error("Invalid payroll year"));
            }

            var payrolls = await _payrollRepository.GetByMonthYear(month, year);
            var data = payrolls.Select(p => new
            {
                id = p.Id,
                employeeId = p.EmployeeId,
                employeeName = p.Employee?.Name,
                employeeEmail = p.Employee?.Email,
                department = p.Employee?.Department?.DepartmentName,
                designation = p.Employee?.Designation?.DesignationName,
                payrollMonth = p.PayrollMonth,
                payrollYear = p.PayrollYear,
                basic = p.Basic,
                hra = p.HRA,
                da = p.DA,
                otherAllowance = p.OtherAllowance,
                grossSalary = p.GrossSalary,
                pf = p.PF,
                esi = p.ESI,
                professionalTax = p.ProfessionalTax,
                lop = p.LOP,
                lopDays = p.LOPDays,
                totalWorkingDays = p.TotalWorkingDays,
                otherDeductions = p.OtherDeductions,
                totalDeductions = p.TotalDeductions,
                netSalary = p.NetSalary,
                status = p.Status,
                createdAt = p.CreatedAt
            }).ToList();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyPayroll([FromQuery] int? month, [FromQuery] int? year)
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }

            var payrolls = await _payrollRepository.GetByEmployeeId(employee.Id);

            if (month.HasValue || year.HasValue)
            {
                if (!month.HasValue || !year.HasValue)
                {
                    return BadRequest(ApiResponse.Error("Month and year are required together"));
                }

                if (month.Value < 1 || month.Value > 12 || year.Value <= 0)
                {
                    return BadRequest(ApiResponse.Error("Invalid payroll period"));
                }

                payrolls = payrolls
                    .Where(p => p.PayrollMonth == month.Value && p.PayrollYear == year.Value)
                    .ToList();
            }

            var data = payrolls.Select(p => new
            {
                id = p.Id,
                payrollMonth = p.PayrollMonth,
                payrollYear = p.PayrollYear,
                basic = p.Basic,
                hra = p.HRA,
                da = p.DA,
                otherAllowance = p.OtherAllowance,
                grossSalary = p.GrossSalary,
                pf = p.PF,
                esi = p.ESI,
                professionalTax = p.ProfessionalTax,
                lop = p.LOP,
                lopDays = p.LOPDays,
                totalWorkingDays = p.TotalWorkingDays,
                otherDeductions = p.OtherDeductions,
                totalDeductions = p.TotalDeductions,
                netSalary = p.NetSalary,
                status = p.Status,
                createdAt = p.CreatedAt
            }).ToList();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost("update")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> UpdatePayroll([FromBody] PayrollUpdateRequest request)
        {
            if (request.PayrollId == Guid.Empty)
            {
                return BadRequest(ApiResponse.Error("Invalid payroll ID"));
            }

            if (HasNegativeValues(request))
            {
                return BadRequest(ApiResponse.Error("Payroll values cannot be negative"));
            }

            var payroll = await _payrollRepository.GetById(request.PayrollId);
            if (payroll == null)
            {
                return NotFound(ApiResponse.Error("Payroll record not found"));
            }

            if (string.Equals(payroll.Status, StatusLocked, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse.Error("Locked payroll cannot be updated"));
            }

            payroll.Basic = Round2(request.Basic);
            payroll.HRA = Round2(request.HRA);
            payroll.DA = Round2(request.DA);
            payroll.OtherAllowance = Round2(request.OtherAllowance);
            payroll.GrossSalary = Round2(request.Basic + request.HRA + request.DA + request.OtherAllowance);

            payroll.PF = Round2(request.PF);
            payroll.ESI = Round2(request.ESI);
            payroll.ProfessionalTax = Round2(request.ProfessionalTax);
            payroll.LOP = Round2(request.LOP);
            payroll.LOPDays = Round2(request.LOPDays);
            payroll.OtherDeductions = Round2(request.OtherDeductions);
            payroll.TotalDeductions = Round2(
                payroll.PF + payroll.ESI + payroll.ProfessionalTax + payroll.LOP + payroll.OtherDeductions);
            payroll.NetSalary = Round2(payroll.GrossSalary - payroll.TotalDeductions);

            await _payrollRepository.Update(payroll);

            return Ok(ApiResponse.Ok(null, "Payroll updated successfully"));
        }

        [HttpPost("update-status/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] PayrollStatusUpdateRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Status))
            {
                return BadRequest(ApiResponse.Error("Status is required"));
            }

            var payroll = await _payrollRepository.GetById(id);
            if (payroll == null)
            {
                return NotFound(ApiResponse.Error("Payroll record not found"));
            }

            var nextStatus = NormalizeStatus(request.Status);
            if (nextStatus == null)
            {
                return BadRequest(ApiResponse.Error("Invalid status"));
            }

            if (!IsValidTransition(payroll.Status, nextStatus))
            {
                return BadRequest(ApiResponse.Error("Invalid status transition"));
            }

            payroll.Status = nextStatus;
            await _payrollRepository.Update(payroll);

            return Ok(ApiResponse.Ok(null, "Payroll status updated successfully"));
        }

        private static decimal Round2(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        private async Task<decimal> CalculateUnpaidLeaveDays(
            Guid employeeId,
            DateTime monthStart,
            DateTime monthEnd,
            HashSet<DateTime> holidayDates)
        {
            var leaves = await _leaveRepository.GetOverlappingByEmployeeId(
                employeeId,
                monthStart,
                monthEnd,
                status: "Approved");

            if (leaves.Count == 0)
            {
                return 0m;
            }

            decimal totalUnpaidDays = 0m;

            foreach (var leave in leaves)
            {
                if (leave.LeaveType == null || leave.LeaveType.IsPaid)
                {
                    continue;
                }

                var overlapStart = leave.FromDate.Date < monthStart ? monthStart : leave.FromDate.Date;
                var overlapEnd = leave.ToDate.Date > monthEnd ? monthEnd : leave.ToDate.Date;
                if (overlapStart > overlapEnd)
                {
                    continue;
                }

                var days = (overlapEnd - overlapStart).Days + 1;
                var holidayCount = holidayDates.Count(d => d >= overlapStart && d <= overlapEnd);
                var workingDays = days - holidayCount;
                if (workingDays > 0)
                {
                    totalUnpaidDays += workingDays;
                }
            }

            return totalUnpaidDays;
        }

        private static bool HasNegativeValues(PayrollUpdateRequest request)
        {
            return request.Basic < 0 ||
                   request.HRA < 0 ||
                   request.DA < 0 ||
                   request.OtherAllowance < 0 ||
                   request.PF < 0 ||
                   request.ESI < 0 ||
                   request.ProfessionalTax < 0 ||
                   request.LOP < 0 ||
                   request.LOPDays < 0 ||
                   request.OtherDeductions < 0;
        }

        private static string? NormalizeStatus(string status)
        {
            if (string.Equals(status, StatusDraft, StringComparison.OrdinalIgnoreCase))
            {
                return StatusDraft;
            }

            if (string.Equals(status, StatusProcessed, StringComparison.OrdinalIgnoreCase))
            {
                return StatusProcessed;
            }

            if (string.Equals(status, StatusLocked, StringComparison.OrdinalIgnoreCase))
            {
                return StatusLocked;
            }

            return null;
        }

        private static bool IsValidTransition(string currentStatus, string nextStatus)
        {
            if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(currentStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(nextStatus, StatusProcessed, StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(currentStatus, StatusProcessed, StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(nextStatus, StatusLocked, StringComparison.OrdinalIgnoreCase);
            }

            return string.Equals(currentStatus, StatusLocked, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(nextStatus, StatusLocked, StringComparison.OrdinalIgnoreCase);
        }
    }
}
