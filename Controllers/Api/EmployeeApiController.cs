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
    public class EmployeeApiController : CommonDataController
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IUserRepository _userRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IDesignationRepository _designationRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly ILeaveBalanceSettingRepository _leaveBalanceSettingRepository;
        private readonly ILeaveBalanceRepository _leaveBalanceRepository;
        private readonly ISalaryStructureRepository _salaryStructureRepository;

        public EmployeeApiController(
            IEmployeeRepository employeeRepository,
            IUserRepository userRepository,
            IDepartmentRepository departmentRepository,
            IDesignationRepository designationRepository,
            IRoleRepository roleRepository,
            ILeaveBalanceSettingRepository leaveBalanceSettingRepository,
            ILeaveBalanceRepository leaveBalanceRepository,
            ISalaryStructureRepository salaryStructureRepository)
        {
            _employeeRepository = employeeRepository;
            _userRepository = userRepository;
            _departmentRepository = departmentRepository;
            _designationRepository = designationRepository;
            _roleRepository = roleRepository;
            _leaveBalanceSettingRepository = leaveBalanceSettingRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
            _salaryStructureRepository = salaryStructureRepository;
        }

        [HttpGet("getdropdowns")]
        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> GetDropdowns()
        {

            var departments = await _departmentRepository.GetAll();
            var roles = await _roleRepository.GetAll();

            var data = new
            {
                departments = departments.Select(d => new { id = d.Id, name = d.DepartmentName }),
                roles = roles.Where(r => r.IsActive && !r.Name.Equals("HR Admin", StringComparison.OrdinalIgnoreCase))
                            .Select(r => new { id = r.Id, name = r.Name })
            };

            return Ok(ApiResponse.Ok(data));

        }

        [HttpGet("getdesignations/{departmentId}")]
        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> GetDesignations(int departmentId)
        {
            var designations = await _designationRepository.GetByDepartment(departmentId);

            var designationList = designations.Select(d => new
            {
                id = d.Id,
                name = d.DesignationName
            }).ToList();

            return Ok(ApiResponse.Ok(designationList));
        }

        [HttpGet("leave-balance-years")]
        public async Task<IActionResult> GetLeaveBalanceYears([FromQuery] Guid? employeeId)
        {
            var years = await GetFinancialYearsForEmployee(employeeId);
            return Ok(ApiResponse.Ok(years));
        }
        [HttpGet("financial-years")]
        public async Task<IActionResult> GetLeaveBalanceYearsForCurrentEmployee()
        {
            var employee = await _employeeRepository.GetByUserId(CurrentUserId);
            if (employee == null)
                return NotFound(ApiResponse.Error("Employee not found"));

            var years = await GetFinancialYearsForEmployee(employee.Id);
            return Ok(ApiResponse.Ok(years));
        }
        private async Task<List<string>> GetFinancialYearsForEmployee(Guid? employeeId)
        {
            var activeYears = await _leaveBalanceSettingRepository.GetActiveFinancialYearsAsync();
            if (employeeId.HasValue)
            {
                var employeeYears = await _leaveBalanceRepository.GetFinancialYearsByEmployeeId(employeeId.Value);
                return activeYears.Union(employeeYears)
                    .OrderByDescending(y => y)
                    .ToList();
            }
            return activeYears.OrderByDescending(y => y).ToList();
        }
        [HttpGet("leave-balance-defaults")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetLeaveBalanceDefaults([FromQuery] string financialYear)
        {
            if (string.IsNullOrWhiteSpace(financialYear))
            {
                return BadRequest(ApiResponse.Error("Financial year is required"));
            }

            var settings = await _leaveBalanceSettingRepository.GetActiveByFinancialYearAsync(financialYear);
            var data = settings.Select(s => new
            {
                leaveTypeId = s.LeaveTypeId,
                leaveTypeName = s.LeaveType?.Name,
                leaveTypeCode = s.LeaveType?.Code,
                allocated = s.DefaultAllocated,
                financialYear = s.FinancialYear
            }).ToList();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpGet("leave-balances/{employeeId}")]
        public async Task<IActionResult> GetLeaveBalances(Guid employeeId, [FromQuery] string financialYear)
        {
            if (string.IsNullOrWhiteSpace(financialYear))
            {
                return BadRequest(ApiResponse.Error("Financial year is required"));
            }

            var settings = await _leaveBalanceSettingRepository.GetActiveByFinancialYearAsync(financialYear);
            var existing = await _leaveBalanceRepository.GetByEmployeeId(employeeId, financialYear);

            var existingMap = existing.ToDictionary(e => e.LeaveTypeId, e => e);
            var results = new List<object>();

            foreach (var setting in settings)
            {
                if (existingMap.TryGetValue(setting.LeaveTypeId, out var balance))
                {
                    results.Add(new
                    {
                        leaveTypeId = balance.LeaveTypeId,
                        leaveTypeName = balance.LeaveType?.Name ?? setting.LeaveType?.Name,
                        leaveTypeCode = balance.LeaveType?.Code ?? setting.LeaveType?.Code,
                        allocated = balance.OpeningBalance,
                        used = balance.Used,
                        remaining = balance.RemainingDays,
                        financialYear = balance.FinancialYear
                    });
                }
                else
                {
                    results.Add(new
                    {
                        leaveTypeId = setting.LeaveTypeId,
                        leaveTypeName = setting.LeaveType?.Name,
                        leaveTypeCode = setting.LeaveType?.Code,
                        allocated = setting.DefaultAllocated,
                        used = 0,
                        remaining = (int)Math.Max(0, setting.DefaultAllocated),
                        financialYear = setting.FinancialYear
                    });
                }
            }

            foreach (var extra in existing.Where(e => !settings.Any(s => s.LeaveTypeId == e.LeaveTypeId)))
            {
                results.Add(new
                {
                    leaveTypeId = extra.LeaveTypeId,
                    leaveTypeName = extra.LeaveType?.Name,
                    leaveTypeCode = extra.LeaveType?.Code,
                    allocated = extra.OpeningBalance,
                    used = extra.Used,
                    remaining = extra.RemainingDays,
                    financialYear = extra.FinancialYear
                });
            }

            return Ok(ApiResponse.Ok(results));
        }

        [HttpGet("getmanagers/{roleId}")]
        public async Task<IActionResult> GetManagers(int roleId)
        {
            var role = await _roleRepository.GetById(roleId);
            if (role == null)
            {
                return NotFound(ApiResponse.Error("Role not found"));
            }

            var allEmployees = await _employeeRepository.GetAll();
            List<object> managers = new List<object>();

            string roleName = role.Name.Trim();

            if (roleName.Equals("HR Manager", StringComparison.OrdinalIgnoreCase))
            {
                // HR Manager reports to HR Admin - return HR Admin user
                var hrAdminRole = (await _roleRepository.GetAll())
                    .FirstOrDefault(r => r.Name.Equals("HR Admin", StringComparison.OrdinalIgnoreCase));

                if (hrAdminRole != null)
                {
                    var hrAdminUser = allEmployees
                        .Where(e => e.User.RoleId == hrAdminRole.Id)
                        .Select(e => new { id = e.Id, name = e.Name, role = "HR Admin" })
                        .FirstOrDefault();

                    if (hrAdminUser != null)
                    {
                        managers.Add(hrAdminUser);
                    }
                }
            }
            else if (roleName.Equals("Team Manager", StringComparison.OrdinalIgnoreCase))
            {
                // Team Manager reports to HR Manager - show all HR Managers
                var hrManagerRole = (await _roleRepository.GetAll())
                    .FirstOrDefault(r => r.Name.Equals("HR Manager", StringComparison.OrdinalIgnoreCase));

                if (hrManagerRole != null)
                {
                    managers = allEmployees
                        .Where(e => e.User.RoleId == hrManagerRole.Id)
                        .Select(e => new { id = e.Id, name = e.Name, role = "HR Manager" })
                        .Cast<object>()
                        .ToList();
                }
            }
            else if (roleName.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                // Employee can report to HR Manager or Team Manager
                var hrManagerRole = (await _roleRepository.GetAll())
                    .FirstOrDefault(r => r.Name.Equals("HR Manager", StringComparison.OrdinalIgnoreCase));

                var teamManagerRole = (await _roleRepository.GetAll())
                    .FirstOrDefault(r => r.Name.Equals("Team Manager", StringComparison.OrdinalIgnoreCase));

                if (hrManagerRole != null)
                {
                    var hrManagers = allEmployees
                        .Where(e => e.User.RoleId == hrManagerRole.Id)
                        .Select(e => new { id = e.Id, name = e.Name, role = "HR Manager" });
                    managers.AddRange(hrManagers);
                }

                if (teamManagerRole != null)
                {
                    var teamManagers = allEmployees
                        .Where(e => e.User.RoleId == teamManagerRole.Id)
                        .Select(e => new { id = e.Id, name = e.Name, role = "Team Manager" });
                    managers.AddRange(teamManagers);
                }
            }
            return Ok(ApiResponse.Ok(managers));
        }

        [HttpPost("create")]
        [Authorize(Roles = "HR Admin")]

        public async Task<IActionResult> Create([FromBody] EmployeeOnboardingRequest model)
        {
            var existingUser = await _userRepository.GetByUsername(model.Username);
            if (existingUser != null)
            {
                return BadRequest(ApiResponse.Error("Username already exists"));
            }

            var existingEmployee = await _employeeRepository.GetByEmail(model.Email);
            if (existingEmployee != null)
            {
                return BadRequest(ApiResponse.Error("Email already exists"));
            }

            var role = await _roleRepository.GetById(model.RoleId);
            if (role == null)
            {
                return BadRequest(ApiResponse.Error("Invalid role"));
            }

            string roleName = role.Name.Trim();

            if (roleName.Equals("HR Manager", StringComparison.OrdinalIgnoreCase))
            {
                model.ReportingManagerId = AppConstants.HRAdminEmployeeId;
            }
            else if (roleName.Equals("Team Manager", StringComparison.OrdinalIgnoreCase))
            {
                if (!model.ReportingManagerId.HasValue)
                {
                    return BadRequest(ApiResponse.Error("Reporting Manager (HR Manager) is required for Team Manager"));
                }
            }

            else if (roleName.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            {
                if (!model.ReportingManagerId.HasValue)
                {
                    model.ReportingManagerId = AppConstants.HRAdminEmployeeId;
                }
            }

            // Create User first
            var user = new User
            {
                Username = model.Username,
                Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
                RoleId = model.RoleId,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            await _userRepository.Create(user);

            // Create Employee
            var employee = new Employee
            {
                UserId = user.Id,
                Name = model.Name,
                Email = model.Email,
                Phone = model.Phone,
                DepartmentId = model.DepartmentId,
                DesignationId = model.DesignationId,
                ReportingManagerId = model.ReportingManagerId,
                JoiningDate = model.JoiningDate,
                //BasicSalary = model.BasicSalary,
                Status = "Confirmed",
                ConfirmationDate = null,
                EmploymentType = model.EmploymentType,
                PanNumber = model.PanNumber,
                AadhaarNumber = model.AadhaarNumber,
                BankAccountNumber = model.BankAccountNumber,
                BankName = model.BankName,
                IFSC = model.IFSC
            };

            await _employeeRepository.Create(employee);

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

            var effectiveFrom = model.EffectiveFrom.Date;
            var salaryStructure = new SalaryStructure
            {
                EmployeeId = employee.Id,
                Basic = model.Basic,
                HRA = model.HRA,
                DA = model.DA,
                OtherAllowance = model.OtherAllowance,
                EffectiveFrom = effectiveFrom,
                EffectiveTo = model.EffectiveTo?.Date,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            await _salaryStructureRepository.Create(salaryStructure);

            if (model.LeaveBalances != null && model.LeaveBalances.Count > 0)
            {
                await _leaveBalanceRepository.UpsertLeaveBalancesAsync(employee.Id, model.LeaveBalances);
            }

            return Ok(ApiResponse.Ok(null, "Employee onboarded successfully"));
        }



        [HttpGet("GetEmployees")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> GetPaginated([FromQuery] PaginationParams paginationParams)
        {
            try
            {
                var result = await _employeeRepository.GetPaginated(paginationParams);

                var employeeList = result.Data.Select(e => new
                {
                    id = e.Id,
                    userId = e.UserId,
                    name = e.Name,
                    email = e.Email,
                    phone = e.Phone,
                    departmentId = e.DepartmentId,
                    departmentName = e.Department?.DepartmentName ?? "N/A",
                    designationId = e.DesignationId,
                    designationName = e.Designation?.DesignationName ?? "N/A",
                    reportingManagerId = e.ReportingManagerId,
                    reportingManagerName = e.ReportingManager?.Name ?? "N/A",
                    joiningDate = e.JoiningDate,
                    //basicSalary = e.BasicSalary,
                    status = e.Status ?? "Probation",
                    confirmationDate = e.ConfirmationDate,
                    employmentType = e.EmploymentType,
                    role = e.User?.Role?.Name ?? "N/A",
                    isActive = e.User?.IsActive ?? false
                }).ToList();

                var paginatedResult = new
                {
                    data = employeeList,
                    totalRecords = result.TotalRecords,
                    totalPages = result.TotalPages,
                    currentPage = result.CurrentPage,
                    pageSize = result.PageSize,
                    hasPreviousPage = result.HasPreviousPage,
                    hasNextPage = result.HasNextPage
                };

                return Ok(ApiResponse.Ok(paginatedResult));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
        [HttpGet("getbyid/{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                var employee = await _employeeRepository.GetById(id);
                if (employee == null)
                {
                    return NotFound(ApiResponse.Error("Employee not found"));
                }

                var activeSalary = await _salaryStructureRepository.GetActiveByEmployeeId(employee.Id);
                var activeSalaryData = activeSalary == null ? null : new
                {
                    basic = activeSalary.Basic,
                    hra = activeSalary.HRA,
                    da = activeSalary.DA,
                    otherAllowance = activeSalary.OtherAllowance,
                    effectiveFrom = activeSalary.EffectiveFrom,
                    effectiveTo = activeSalary.EffectiveTo,
                    isActive = activeSalary.IsActive
                };

                var employeeData = new
                {
                    id = employee.Id,
                    userId = employee.UserId,
                    name = employee.Name,
                    email = employee.Email,
                    phone = employee.Phone,
                    currentRoleId = employee.User.RoleId,

                    departmentId = employee.DepartmentId,
                    departmentName = employee.Department?.DepartmentName ?? "N/A",
                    designationId = employee.DesignationId,
                    designationName = employee.Designation?.DesignationName ?? "N/A",

                    reportingManagerId = employee.ReportingManagerId,
                    reportingManagerName = employee.ReportingManager?.Name ?? "N/A",

                    joiningDate = employee.JoiningDate,
                    status = employee.Status ?? "Probation",
                    confirmationDate = employee.ConfirmationDate,
                    employmentType = employee.EmploymentType,

                    //basicSalary = employee.BasicSalary,
                    panNumber = employee.PanNumber,
                    aadhaarNumber = employee.AadhaarNumber,
                    bankAccountNumber = employee.BankAccountNumber,
                    bankName = employee.BankName,
                    ifsc = employee.IFSC,
                    appointmentLetterPath = employee.AppointmentLetterPath,

                    username = employee.User?.Username ?? "N/A",
                    role = employee.User?.Role?.Name ?? "N/A",
                    isActive = employee.User?.IsActive ?? false,
                    createdDate = employee.User?.CreatedDate,
                    lastLogin = employee.User?.LastLogin,
                    activeSalary = activeSalaryData
                };

                return Ok(ApiResponse.Ok(employeeData));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpPost("update")]
        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> Update([FromBody] EmployeeUpdateRequest model)
        {

            if (model.Id == Guid.Empty)
            {
                return BadRequest(ApiResponse.Error("Invalid employee ID"));
            }
            var isDefaultHRAdmin = await _employeeRepository.IsDefaultHRAdmin(model.Id);
            if (isDefaultHRAdmin)
            {
                return BadRequest(ApiResponse.Error("Default HR Admin employee cannot be edited"));
            }
            var employee = await _employeeRepository.GetById(model.Id);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }

            var existingEmployee = await _employeeRepository.GetByEmail(model.Email);
            if (existingEmployee != null && existingEmployee.Id != model.Id)
            {
                return BadRequest(ApiResponse.Error("Email already exists"));
            }

            var existingUser = await _userRepository.GetByUsername(model.Username);
            if (existingUser != null && existingUser.Id != employee.UserId)
            {
                return BadRequest(ApiResponse.Error("Username already exists"));
            }

            employee.Name = model.Name;
            employee.Email = model.Email;
            employee.Phone = model.Phone;
            employee.DepartmentId = model.DepartmentId;
            employee.DesignationId = model.DesignationId;
            employee.ReportingManagerId = model.ReportingManagerId;
            employee.JoiningDate = model.JoiningDate;
            //employee.BasicSalary = model.BasicSalary;
            employee.EmploymentType = model.EmploymentType;
            employee.PanNumber = model.PanNumber;
            employee.AadhaarNumber = model.AadhaarNumber;
            employee.BankAccountNumber = model.BankAccountNumber;
            employee.BankName = model.BankName;
            employee.IFSC = model.IFSC;

            await _employeeRepository.Update(employee);

            var user = await _userRepository.GetById(employee.UserId);
            if (user != null)
            {
                user.Username = model.Username;
                user.RoleId = model.RoleId;
                await _userRepository.Update(user);
            }

            if (model.LeaveBalances != null && model.LeaveBalances.Count > 0)
            {
                await _leaveBalanceRepository.UpsertLeaveBalancesAsync(employee.Id, model.LeaveBalances);
            }

            return Ok(ApiResponse.Ok(null, "Employee updated successfully"));
        }

        [HttpPost("update-status/{id}")]
        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] EmployeeStatusUpdateRequest request)
        {
            var isDefaultHRAdmin = await _employeeRepository.IsDefaultHRAdmin(id);
            if (isDefaultHRAdmin)
            {
                return BadRequest(ApiResponse.Error("Default HR Admin employee status cannot be changed"));
            }

            var employee = await _employeeRepository.GetById(id);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }

            var user = await _userRepository.GetById(employee.UserId);
            if (user == null)
            {
                return NotFound(ApiResponse.Error("User not found"));
            }

            user.IsActive = request.IsActive;
            await _userRepository.Update(user);

            return Ok(ApiResponse.Ok(null, "Employee status updated successfully"));
        }

        [HttpPost("delete/{id}")]
        [Authorize(Roles = "HR Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var isDefaultHRAdmin = await _employeeRepository.IsDefaultHRAdmin(id);
            if (isDefaultHRAdmin)
            {
                return BadRequest(ApiResponse.Error("Default HR Admin employee cannot be deleted"));
            }

            var employee = await _employeeRepository.GetById(id);
            if (employee == null)
            {
                return NotFound(ApiResponse.Error("Employee not found"));
            }
            var user = await _userRepository.GetById(employee.UserId);
            if (user != null)
            {
                await _userRepository.Delete(user.Id);
            }
            await _employeeRepository.Delete(id);
            return Ok(ApiResponse.Ok(null, "Employee deleted successfully"));
        }
        [HttpGet("isprotected/{id}")]
        public async Task<IActionResult> IsProtected(Guid id)
        {
            try
            {
                var isProtected = await _employeeRepository.IsDefaultHRAdmin(id);
                return Ok(ApiResponse.Ok(new { isProtected }));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }
    }
}
