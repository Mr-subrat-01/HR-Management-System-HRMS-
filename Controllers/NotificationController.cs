using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class NotificationController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Notifications";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Notifications", null, true)
            );
            return View();
        }
    }
}
