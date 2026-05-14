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
    public class DesignationApiController : CommonDataController
    {
        private readonly IDesignationRepository _designationRepository;
        private readonly IDepartmentRepository _departmentRepository;

        public DesignationApiController(
            IDesignationRepository designationRepository,
            IDepartmentRepository departmentRepository)
        {
            _designationRepository = designationRepository;
            _departmentRepository = departmentRepository;
        }

        [HttpGet("getall")]
        public async Task<IActionResult> GetAll()
        {
            var designations = await _designationRepository.GetAll();

            var designationList = designations.Select(d => new
            {
                id = d.Id,
                designationName = d.DesignationName,
                departmentId = d.DepartmentId,
                departmentName = d.Department?.DepartmentName ?? "N/A"
            }).ToList();

            return Ok(ApiResponse.Ok(designationList));
        }

        [HttpGet("getdepartments")]
        public async Task<IActionResult> GetDepartments()
        {
            var departments = await _departmentRepository.GetAll();
            var departmentList = departments.Select(d => new
            {
                id = d.Id,
                departmentName = d.DepartmentName
            }).ToList();

            return Ok(ApiResponse.Ok(departmentList));
        }

        [HttpGet("getbyid/{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var designation = await _designationRepository.GetById(id);
            if (designation != null)
            {
                var data = new
                {
                    id = designation.Id,
                    designationName = designation.DesignationName,
                    departmentId = designation.DepartmentId
                };
                return Ok(ApiResponse.Ok(data));
            }
            return NotFound(ApiResponse.Error("Designation not found"));
        }

        [HttpPost("create")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Create([FromBody] DesignationRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.DesignationName))
            {
                return BadRequest(ApiResponse.Error("Designation name is required"));
            }

            if (model.DepartmentId <= 0)
            {
                return BadRequest(ApiResponse.Error("Department is required"));
            }

            // Check if designation already exists in this department
            var existing = await _designationRepository.GetByNameAndDepartment(model.DesignationName, model.DepartmentId);
            if (existing != null)
            {
                return BadRequest(ApiResponse.Error("Designation with this name already exists in this department"));
            }

            var designation = new Designation
            {
                DesignationName = model.DesignationName.Trim(),
                DepartmentId = model.DepartmentId
            };

            await _designationRepository.Create(designation);
            return Ok(ApiResponse.Ok(null, "Designation created successfully"));
        }

        [HttpPost("update")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Update([FromBody] DesignationRequest model)
        {
            if (model.Id <= 0)
            {
                return BadRequest(ApiResponse.Error("Invalid designation ID"));
            }

            if (string.IsNullOrWhiteSpace(model.DesignationName))
            {
                return BadRequest(ApiResponse.Error("Designation name is required"));
            }

            if (model.DepartmentId <= 0)
            {
                return BadRequest(ApiResponse.Error("Department is required"));
            }

            var designation = await _designationRepository.GetById(model.Id);
            if (designation == null)
            {
                return NotFound(ApiResponse.Error("Designation not found"));
            }

            // Check if name is taken by another designation in this department
            var existing = await _designationRepository.GetByNameAndDepartment(model.DesignationName, model.DepartmentId);
            if (existing != null && existing.Id != model.Id)
            {
                return BadRequest(ApiResponse.Error("Designation with this name already exists in this department"));
            }

            designation.DesignationName = model.DesignationName.Trim();
            designation.DepartmentId = model.DepartmentId;
            await _designationRepository.Update(designation);

            return Ok(ApiResponse.Ok(null, "Designation updated successfully"));
        }

        [HttpPost("delete/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Delete(int id)
        {
            var designation = await _designationRepository.GetById(id);
            if (designation == null)
            {
                return NotFound(ApiResponse.Error("Designation not found"));
            }

            await _designationRepository.Delete(id);
            return Ok(ApiResponse.Ok(null, "Designation deleted successfully"));
        }
    }
}

