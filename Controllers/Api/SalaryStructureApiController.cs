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
    public class SalaryStructureApiController : CommonDataController
    {
        private readonly ISalaryStructureRepository _salaryStructureRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public SalaryStructureApiController(
            ISalaryStructureRepository salaryStructureRepository,
            IEmployeeRepository employeeRepository)
        {
            _salaryStructureRepository = salaryStructureRepository;
            _employeeRepository = employeeRepository;
        }

        [HttpGet("getbyemployee/{employeeId}")]
        public async Task<IActionResult> GetByEmployee(Guid employeeId)
        {
            var employee = await _employeeRepository.GetById(employeeId);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }

            var rows = await _salaryStructureRepository.GetByEmployeeId(employeeId);
            var data = rows.Select(s => new
            {
                id = s.Id,
                employeeId = s.EmployeeId,
                basic = s.Basic,
                hra = s.HRA,
                da = s.DA,
                otherAllowance = s.OtherAllowance,
                effectiveFrom = s.EffectiveFrom,
                effectiveTo = s.EffectiveTo,
                isActive = s.IsActive,
                createdAt = s.CreatedAt
            }).ToList();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpGet("getbyid/{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var row = await _salaryStructureRepository.GetById(id);
            if (row == null)
            {
                return NotFound(ApiResponse.Error("Salary structure not found"));
            }

            var data = new
            {
                id = row.Id,
                employeeId = row.EmployeeId,
                basic = row.Basic,
                hra = row.HRA,
                da = row.DA,
                otherAllowance = row.OtherAllowance,
                effectiveFrom = row.EffectiveFrom,
                effectiveTo = row.EffectiveTo,
                isActive = row.IsActive,
                createdAt = row.CreatedAt
            };

            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost("create")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Create([FromBody] SalaryStructureRequest model)
        {
            if (model.EmployeeId == Guid.Empty)
            {
                return BadRequest(ApiResponse.Error("Employee is required"));
            }

            var employee = await _employeeRepository.GetById(model.EmployeeId);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }

            if (model.EffectiveFrom == default)
            {
                return BadRequest(ApiResponse.Error("Effective From is required"));
            }

            if (model.EffectiveTo.HasValue && model.EffectiveTo.Value.Date < model.EffectiveFrom.Date)
            {
                return BadRequest(ApiResponse.Error("Effective To cannot be before Effective From"));
            }

            if (model.Basic < 0 || model.HRA < 0 || model.DA < 0 || model.OtherAllowance < 0)
            {
                return BadRequest(ApiResponse.Error("Salary amounts cannot be negative"));
            }

            var salaryStructure = new SalaryStructure
            {
                EmployeeId = model.EmployeeId,
                Basic = model.Basic,
                HRA = model.HRA,
                DA = model.DA,
                OtherAllowance = model.OtherAllowance,
                EffectiveFrom = model.EffectiveFrom.Date,
                EffectiveTo = model.EffectiveTo?.Date,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            await _salaryStructureRepository.Create(salaryStructure);
            return Ok(ApiResponse.Ok(null, "Salary structure created successfully"));
        }

        [HttpPost("update")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Update([FromBody] SalaryStructureUpdateRequest model)
        {
            if (model.Id == Guid.Empty)
            {
                return BadRequest(ApiResponse.Error("Invalid salary structure ID"));
            }

            var existing = await _salaryStructureRepository.GetById(model.Id);
            if (existing == null)
            {
                return NotFound(ApiResponse.Error("Salary structure not found"));
            }

            if (model.EffectiveFrom == default)
            {
                return BadRequest(ApiResponse.Error("Effective From is required"));
            }

            if (model.EffectiveTo.HasValue && model.EffectiveTo.Value.Date < model.EffectiveFrom.Date)
            {
                return BadRequest(ApiResponse.Error("Effective To cannot be before Effective From"));
            }

            if (model.Basic < 0 || model.HRA < 0 || model.DA < 0 || model.OtherAllowance < 0)
            {
                return BadRequest(ApiResponse.Error("Salary amounts cannot be negative"));
            }

            existing.Basic = model.Basic;
            existing.HRA = model.HRA;
            existing.DA = model.DA;
            existing.OtherAllowance = model.OtherAllowance;
            existing.EffectiveFrom = model.EffectiveFrom.Date;
            existing.EffectiveTo = model.EffectiveTo?.Date;
            existing.IsActive = model.IsActive;

            await _salaryStructureRepository.Update(existing);
            return Ok(ApiResponse.Ok(null, "Salary structure updated successfully"));
        }

        [HttpPost("delete/{id}")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var existing = await _salaryStructureRepository.GetById(id);
            if (existing == null)
            {
                return NotFound(ApiResponse.Error("Salary structure not found"));
            }

            await _salaryStructureRepository.Delete(id);
            return Ok(ApiResponse.Ok(null, "Salary structure deleted successfully"));
        }
    }
}
