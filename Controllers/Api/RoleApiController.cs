using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RoleApiController : CommonDataController
    {
        private readonly IRoleRepository _roleRepository;

        public RoleApiController(IRoleRepository roleRepository)
        {
            _roleRepository = roleRepository;
        }

        [HttpGet("getall")]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var roles = await _roleRepository.GetAll();

                var roleList = roles.Select(r => new
                {
                    id = r.Id,
                    name = r.Name,
                    isActive = r.IsActive,
                    userCount = r.Users?.Count ?? 0
                }).ToList();

                return Ok(ApiResponse.Ok(roleList));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
        [HttpPost("updatestatus")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> UpdateStatus([FromBody] RoleRequest model)
        {
            try
            {
                if (model.Id <= 0)
                {
                    return BadRequest(ApiResponse.Error("Invalid role ID"));
                }

                var role = await _roleRepository.GetById(model.Id);
                if (role == null)
                {
                    return NotFound(ApiResponse.Error("Role not found"));
                }

                // Protect HR Admin role from status change
                if (role.Name.Trim().Equals("HR Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(ApiResponse.Error("HR Admin role status cannot be changed"));
                }

                role.IsActive = model.IsActive;
                await _roleRepository.Update(role);

                return Ok(ApiResponse.Ok(null, $"Role status updated to {(model.IsActive ? "Active" : "Inactive")}"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
    }
}
