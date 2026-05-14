using HRMS.Models.Utils;
using HRMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    [Authorize]
    public class EmployeeController : BaseController
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Employee Management";
            SetBreadcrumb(
                new BreadcrumbItem("Dashbaord", Url.Action("Index", "Dashbaord")),
                new BreadcrumbItem("Employee Management", null, true)
                );
            return View();
        }
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public IActionResult Create()
        {
            ViewData["Title"] = "Employee Onboarding";
            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Employees", Url.Action("Index", "Employee")),
                new BreadcrumbItem("Onboarding", null, true)
            );
            return View();
        }
        public IActionResult Details(Guid id)
        {
            ViewData["Title"] = "Employee Details";
            ViewBag.EmployeeId = id;

            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Employees", Url.Action("Index", "Employee")),
                new BreadcrumbItem("Details", null, true)
            );

            return View();
        }
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public IActionResult SalaryStructure(Guid id)
        {
            ViewData["Title"] = "Salary Structure";
            ViewBag.EmployeeId = id;

            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Employees", Url.Action("Index", "Employee")),
                new BreadcrumbItem("Salary Structure", null, true)
            );

            return View();
        }
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public IActionResult Edit(Guid id)
        {
            ViewData["Title"] = "Edit Employee";
            ViewBag.EmployeeId = id;

            SetBreadcrumb(
                new BreadcrumbItem("Dashboard", Url.Action("Index", "Dashboard")),
                new BreadcrumbItem("Employees", Url.Action("Index", "Employee")),
                new BreadcrumbItem("Edit", null, true)
            );

            return View();
        }
    }
}
