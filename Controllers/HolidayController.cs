using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class HolidayController : BaseController
    {
        [Authorize(Roles = "HR Admin")]
        public IActionResult Index()
        {
            ViewData["Title"] = "Holiday Management";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Holiday Management", null, true)
                );
            return View();
        }

        [Authorize(Roles = "HR Admin")]
        public IActionResult Upload()
        {
            
            ViewData["Title"] = "Upload Holidays";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Upload Holidays", null, true)
                );
            return View();
        }
        public IActionResult Calendar()
        {
             ViewData["Title"] = "Holiday Calendar";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Holiday Calendar", null, true)
                );
            return View();
        }
    }
}
