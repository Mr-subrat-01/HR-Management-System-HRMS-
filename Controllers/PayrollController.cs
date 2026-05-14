using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class PayrollController : BaseController
    {
        [Authorize(Roles = "HR Admin,HR Manager")]
        public IActionResult Index()
        {
            ViewData["Title"] = "Payroll";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Payroll", null, true)
            );
            return View();
        }

        public IActionResult MyPayslips()
        {
            ViewData["Title"] = "My Payslips";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("My Payslips", null, true)
            );
            return View();
        }
    }
}
