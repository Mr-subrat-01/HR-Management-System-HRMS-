using HRMS.Models.Utils;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers
{
    public class BaseController : Controller
    {
        protected void SetBreadcrumb(params BreadcrumbItem[] breadcrumbs)
        {
            ViewBag.Breadcrumbs = breadcrumbs.ToList();
        }
    }
}
