using HRMS.Models.Utils;
using HRMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize(Roles = $"{RoleNames.HrAdmin}")]
    public class RoleController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Roles";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Roles", null, true)
            );
            return View();
        }
    }
}
