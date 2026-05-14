using HRMS.Models.Utils;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    public class AccountController : BaseController
    {
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
                return View();
            }
        }
        [Authorize]
        public IActionResult AccessDenied()
        {
            return View();
        }
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }
        [Authorize]
        public IActionResult Profile()
        {
            ViewData["Title"] = "My Profile";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("My Profile", null, true)
            );
            return View();
        }
        [Authorize]
        public IActionResult WorkflowHistory()
        {
            ViewData["Title"] = "Workflow History";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Workflow History", null, true)
            );
            return View();
        }
    }
}
