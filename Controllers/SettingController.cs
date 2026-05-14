using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class SettingController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Settings";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashbaord")),
                new BreadcrumbItem("Settings",null, true)
                );
            return View();
        }
    }
}
