using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HRMS.Models.Utils;
using HRMS.Models;

namespace HRMS.Controllers;

[Authorize]
public class LeaveController : BaseController
{
    public IActionResult Index()
    {
        ViewData["Title"] = "Leave Management";
        SetBreadcrumb(
            new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
            new BreadcrumbItem("Leave Management", null, true)
            );
        return View();
    }
    [Authorize(Roles =$"{RoleNames.HrAdmin}")]
    public IActionResult LeaveTypes()
    {
        ViewData["Title"] = "Leave Types";
        SetBreadcrumb(
            new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
            new BreadcrumbItem("Leave Types", null, true)
            );
        return View();
    }
    [Authorize(Roles =$"{RoleNames.HrAdmin}")]
    public IActionResult LeaveBalanceSettings()
    {
        ViewData["Title"] = "Leave Balance";
        SetBreadcrumb(
            new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
            new BreadcrumbItem("Leave Balance Settings", null, true)
            );
        return View();
    }
}
