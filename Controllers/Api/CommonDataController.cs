using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HRMS.Controllers.Api
{
     
    public class CommonDataController : ControllerBase
    {
        protected Guid CurrentUserId
        {
            get
            {
                var userId = User.Claims?.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
                return Guid.TryParse(userId, out var guid) ? guid : Guid.Empty;
            }
        }
        protected string CurrentUserRole
        {
            get
            {
                var role = User.Claims?.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
                return string.IsNullOrEmpty(role) ? string.Empty : role;
            }
        }
    }
}
