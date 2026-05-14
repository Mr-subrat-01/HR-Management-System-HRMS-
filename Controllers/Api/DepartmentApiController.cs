using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DepartmentApiController : CommonDataController
    {
        private readonly IDepartmentRepository _departmentRepository;

        public DepartmentApiController(IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        [HttpGet("getall")]
        public async Task<IActionResult> GetAll()
        {
            var departments = await _departmentRepository.GetAll();

            var departmentList = departments.Select(d => new
            {
                id = d.Id,
                departmentName = d.DepartmentName,
                designationCount = d.Designations?.Count ?? 0
            }).ToList();

            return Ok(ApiResponse.Ok(departmentList));
        }

        [HttpGet("getbyid/{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var department = await _departmentRepository.GetById(id);
            if (department != null)
            {
                return Ok(ApiResponse.Ok(department));
            }
            return NotFound(ApiResponse.Error("Department not found"));
        }

        [HttpPost("create")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]

        public async Task<IActionResult> Create([FromBody] DepartmentRequest model)
        {

            if (string.IsNullOrWhiteSpace(model.DepartmentName))
            {
                return BadRequest(ApiResponse.Error("Department name is required"));
            }

            // Check if department already exists
            var existing = await _departmentRepository.GetByName(model.DepartmentName);
            if (existing != null)
            {
                return BadRequest(ApiResponse.Error("Department with this name already exists"));
            }

            var department = new Department
            {
                DepartmentName = model.DepartmentName.Trim()
            };

            await _departmentRepository.Create(department);
            return Ok(ApiResponse.Ok(null, "Department created successfully"));
        }

        [HttpPost("update")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Update([FromBody] DepartmentRequest model)
        {
            if (model.Id <= 0)
            {
                return BadRequest(ApiResponse.Error("Invalid department ID"));
            }

            if (string.IsNullOrWhiteSpace(model.DepartmentName))
            {
                return BadRequest(ApiResponse.Error("Department name is required"));
            }

            var department = await _departmentRepository.GetById(model.Id);
            if (department == null)
            {
                return NotFound(ApiResponse.Error("Department not found"));
            }

            var existing = await _departmentRepository.GetByName(model.DepartmentName);
            if (existing != null && existing.Id != model.Id)
            {
                return BadRequest(ApiResponse.Error("Department with this name already exists"));
            }

            department.DepartmentName = model.DepartmentName.Trim();
            await _departmentRepository.Update(department);

            return Ok(ApiResponse.Ok(null, "Department updated successfully"));
        }

        [HttpPost("delete/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Delete(int id)
        {
            var department = await _departmentRepository.GetById(id);
            if (department == null)
            {
                return NotFound(ApiResponse.Error("Department not found"));
            }

            await _departmentRepository.Delete(id);
            return Ok(ApiResponse.Ok(null, "Department deleted successfully"));

        }
    }
}
