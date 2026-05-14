using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize(Roles = $"{RoleNames.HrAdmin}")]
    public class DesignationController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Designations";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Designations", null, true)
            );
            return View();
        }
    }
}
