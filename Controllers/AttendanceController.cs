using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class AttendanceController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "My Attendance";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("My Attendance", null, true)
            );
            return View();
        }

        [Authorize(Roles = "HR Admin,HR Manager")]
        public IActionResult AllAttendance()
        {
            ViewData["Title"] = "All Attendance";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("All Attendance", null, true)
            );
            return View();
        }

        [Authorize(Roles = "HR Admin")]
        public IActionResult Settings()
        {
            ViewData["Title"] = "Attendance Settings";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Attendance Settings", null, true)
            );
            return View();
        }
    }
}
