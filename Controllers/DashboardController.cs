using System.Security.Claims;
using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class DashboardController : BaseController
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IDesignationRepository _designationRepository;
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly ILeaveRepository _leaveRepository;
        private readonly IPayrollRepository _payrollRepository;
        private readonly ILeaveBalanceRepository _leaveBalanceRepository;

        public DashboardController(
            IEmployeeRepository employeeRepository,
            IDepartmentRepository departmentRepository,
            IDesignationRepository designationRepository,
            IAttendanceRepository attendanceRepository,
            ILeaveRepository leaveRepository,
            IPayrollRepository payrollRepository,
            ILeaveBalanceRepository leaveBalanceRepository)
        {
            _employeeRepository = employeeRepository;
            _departmentRepository = departmentRepository;
            _designationRepository = designationRepository;
            _attendanceRepository = attendanceRepository;
            _leaveRepository = leaveRepository;
            _payrollRepository = payrollRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
        }

        public IActionResult Index()
        {
            string? role = User.FindFirst(ClaimTypes.Role)?.Value;
            return role switch
            {
                "HR Admin" => RedirectToAction(nameof(HRAdmin)),
                "Team Manager" => RedirectToAction(nameof(TeamManager)),
                "Employee" => RedirectToAction(nameof(Employee)),
                "HR Manager" => RedirectToAction(nameof(Manager)),
                _=> RedirectToAction("AccessDenied", "Account")
            };
        }

        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> HRAdmin()
        {
            ViewData["Title"] = "HR Admin Dashboard";
            
            var today = DateTime.Now.Date;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            var employee = await _employeeRepository.GetByUserId(Guid.Parse(userId));

            var stats = new Dictionary<string, object>
            {
                { "TotalEmployees", (await _employeeRepository.GetAll()).Count(e => e.Status == "Confirmed") },
                { "TotalDepartments", (await _departmentRepository.GetAll()).Count },
                { "TotalDesignations", (await _designationRepository.GetAll()).Count },
                { "AttendanceRate", await GetAttendanceRate(today) },
                { "PendingLeaves", (await _leaveRepository.GetPaginated(new LeavePaginationParams { PageNumber = 1, PageSize = int.MaxValue })).Data.Count(l => l.Status == "Pending") },
                { "DraftPayroll", (await _payrollRepository.GetByMonthYear(DateTime.Now.Month, DateTime.Now.Year)).Count(p => p.Status == "Draft") },
                { "CheckInStatus", await GetCheckInStatus(employee?.Id, today) }
            };

            return View("Admin", stats);
        }

        [Authorize(Roles = "HR Manager")]
        public async Task<IActionResult> Manager()
        {
            ViewData["Title"] = "HR Manager Dashboard";
            
            var today = DateTime.Now.Date;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            var employee = await _employeeRepository.GetByUserId(Guid.Parse(userId));

            var stats = new Dictionary<string, object>
            {
                { "TotalEmployees", (await _employeeRepository.GetAll()).Count() },
                { "PendingLeaves", (await _leaveRepository.GetPaginated(new LeavePaginationParams { PageNumber = 1, PageSize = int.MaxValue })).Data.Count(l => l.Status == "Pending") },
                { "AttendanceRate", await GetHRManagerAttendanceRate(today, employee?.Id) },
                { "NewJoiners", await GetNewJoinersThisMonth() },
                { "CheckInStatus", await GetCheckInStatus(employee?.Id, today) }
            };

            return View("Manager", stats);
        }

        [Authorize(Roles = "Team Manager")]
        public async Task<IActionResult> TeamManager()
        {
            ViewData["Title"] = "Team Manager Dashboard";

            var today = DateTime.Now.Date;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            var manager = await _employeeRepository.GetByUserId(Guid.Parse(userId));

            var teamSize = manager != null ? (await _employeeRepository.GetAll()).Count(e => e.ReportingManagerId == manager.Id) : 0;
            var teamIds = manager != null ? (await _employeeRepository.GetAll()).Where(e => e.ReportingManagerId == manager.Id).Select(e => e.Id).ToList() : new List<Guid>();

            var attendanceToday = await _attendanceRepository.GetAllByDate(today);
            var leaveData = await _leaveRepository.GetPaginated(new LeavePaginationParams { PageNumber = 1, PageSize = int.MaxValue });

            var stats = new Dictionary<string, object>
            {
                { "TeamSize", teamSize },
                { "TodayPresent", attendanceToday.Count(a => teamIds.Contains(a.EmployeeId) && a.Status == "Present") },
                { "TodayAbsent", attendanceToday.Count(a => teamIds.Contains(a.EmployeeId) && a.Status == "Absent") },
                { "OnLeave", leaveData.Data.Count(l => l.FromDate <= today && l.ToDate >= today && teamIds.Contains(l.EmployeeId) && l.Status == "Approved") },
                { "PendingApprovals", leaveData.Data.Count(l => l.Status == "Pending" && teamIds.Contains(l.EmployeeId)) },
                { "TeamAttendanceRate", await GetTeamManagerAttendanceRate(today, manager?.Id) },
                { "CheckInStatus", await GetCheckInStatus(manager?.Id, today) }
            };

            return View("TeamManager", stats);
        }

        [Authorize(Roles = "Team Manager, HR Manager")]
        public async Task<IActionResult> MyTeamMembers()
        {
            ViewData["Title"] = "My Team Members";

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            var currentUser = await _employeeRepository.GetByUserId(Guid.Parse(userId));

            if (currentUser == null)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var teamMembers = new List<Employee>();

            if (User.IsInRole("Team Manager"))
            {
                teamMembers = [.. (await _employeeRepository.GetAll()).Where(e => e.ReportingManagerId == currentUser.Id)];
            }
            else if (User.IsInRole("HR Manager"))
            {
                teamMembers = [.. (await _employeeRepository.GetAll()).Where(e => e.ReportingManagerId == currentUser.Id)];
            }

            return View(teamMembers);
        }

        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Employee()
        {
            ViewData["Title"] = "Employee Dashboard";

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            var employee = await _employeeRepository.GetByUserId(Guid.Parse(userId));
            var today = DateTime.Now.Date;
            var thisMonthStart = new DateTime(today.Year, today.Month, 1);
            var thisMonthEnd = thisMonthStart.AddMonths(1).AddDays(-1);

            var stats = new Dictionary<string, object>
            {
                { "LeaveBalance", await GetEmployeeLeaveBalance(employee?.Id) },
                { "AttendanceThisMonth", await GetEmployeeAttendanceRate(employee?.Id, thisMonthStart, thisMonthEnd) },
                { "PendingRequests", employee != null ? (await _leaveRepository.GetByEmployeeId(employee.Id)).Count(l => l.Status == "Pending") : 0 },
                { "CheckInStatus", await GetCheckInStatus(employee?.Id, today) }
            };

            return View("Employee", stats);
        }

        private async Task<decimal> GetAttendanceRate(DateTime date)
        {
            var allEmployees = await _employeeRepository.GetAll();
            var totalEmployees = allEmployees.Count();
            if (totalEmployees == 0) return 0;

            var attendanceToday = await _attendanceRepository.GetAllByDate(date);
            var presentCount = attendanceToday.Count(a => a.Status == "Present");
            return Math.Round((decimal)presentCount / totalEmployees * 100, 2);
        }

        private async Task<decimal> GetHRManagerAttendanceRate(DateTime date, Guid? hrManagerId)
        {
            // For HR Manager, show attendance for all employees they manage
            // For now, showing all employees - can be modified to show department-specific if needed
            return await GetAttendanceRate(date);
        }

        private async Task<decimal> GetTeamManagerAttendanceRate(DateTime date, Guid? managerId)
        {
            if (managerId == null) return 0;

            var teamMembers = (await _employeeRepository.GetAll())
                .Where(e => e.ReportingManagerId == managerId)
                .ToList();

            var totalTeamMembers = teamMembers.Count;
            if (totalTeamMembers == 0) return 0;

            var attendanceToday = await _attendanceRepository.GetAllByDate(date);
            var teamIds = teamMembers.Select(e => e.Id).ToList();
            var presentCount = attendanceToday.Count(a => teamIds.Contains(a.EmployeeId) && a.Status == "Present");

            return Math.Round((decimal)presentCount / totalTeamMembers * 100, 2);
        }

        private async Task<int> GetNewJoinersThisMonth()
        {
            var monthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var allEmployees = await _employeeRepository.GetAll();
            return allEmployees.Count(e => e.JoiningDate != null && e.JoiningDate >= monthStart && e.JoiningDate <= DateTime.Now);
        }

        private async Task<string> GetEmployeeLeaveBalance(Guid? employeeId)
        {
            if (employeeId == null) return "0 days";
            
            var balances = await _leaveBalanceRepository.GetByEmployeeId(employeeId.Value);
            var totalBalance = balances.Sum(lb => lb.RemainingDays);
            
            return $"{totalBalance} days";
        }

        private async Task<decimal> GetEmployeeAttendanceRate(Guid? employeeId, DateTime startDate, DateTime endDate)
        {
            if (employeeId == null) return 0;

            var totalDays = (endDate - startDate).Days + 1;
            var employeeAttendance = await _attendanceRepository.GetByEmployeeId(employeeId.Value, startDate, endDate);
            var presentDays = employeeAttendance.Count(a => a.Status == "Present");

            return totalDays == 0 ? 0 : Math.Round((decimal)presentDays / totalDays * 100, 2);
        }

        private async Task<string> GetCheckInStatus(Guid? employeeId, DateTime today)
        {
            if (employeeId == null) return "Not Checked In";

            var attendance = await _attendanceRepository.GetByEmployeeAndDate(employeeId.Value, today);

            if (attendance == null) return "Not Checked In";
            if (attendance.CheckInTime != null && attendance.CheckOutTime != null) return "Checked Out";
            if (attendance.CheckInTime != null) return "Checked In";

            return "Not Checked In";
        }
    }
}
