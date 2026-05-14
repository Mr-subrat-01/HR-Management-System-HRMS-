using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize(Roles = $"{RoleNames.HrAdmin}")]
    public class DepartmentController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Departments";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Departments", null, true)
            );
            return View();
        }

    }
}
