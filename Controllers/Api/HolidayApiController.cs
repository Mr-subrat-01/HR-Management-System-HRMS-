using HRMS.Models;
using HRMS.Models.Utils;
using HRMS.Repositories;
using HRMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class HolidayApiController : CommonDataController
    {
        private readonly IHolidayRepository _holidayRepository;
        private readonly HolidayExcelService _excelService;

        public HolidayApiController(IHolidayRepository holidayRepository, HolidayExcelService excelService)
        {
            _holidayRepository = holidayRepository;
            _excelService = excelService;
        }
        [HttpGet("list")]
        public async Task<IActionResult> GetHolidays([FromQuery] int? year)
        {
            try
            {
                var holidays = year.HasValue
                    ? await _holidayRepository.GetByYear(year.Value)
                    : await _holidayRepository.GetAll();

                return Ok(ApiResponse.Ok(holidays));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int count = 5)
        {
            try
            {
                var holidays = await _holidayRepository.GetUpcoming(count);
                return Ok(ApiResponse.Ok(holidays));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpPost("validate-excel")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> ValidateExcel(IFormFile excelFile)
        {
            try
            {
                if (excelFile == null || excelFile.Length == 0)
                {
                    return BadRequest(ApiResponse.Error("Please select an Excel file"));
                }

                if (!excelFile.FileName.EndsWith(".xlsx"))
                {
                    return BadRequest(ApiResponse.Error("Only .xlsx files are allowed"));
                }

                using var stream = excelFile.OpenReadStream();
                var result = _excelService.ValidateAndParseExcel(stream);

                var duplicateCheck = await _holidayRepository.CheckDuplicates(result.Holidays);

                var existingDates = duplicateCheck.duplicateDates.Select(d => d.Date).ToHashSet();
                var newHolidays = result.Holidays
                    .Where(h => !existingDates.Contains(h.HolidayDate.Date))
                    .ToList();

                var dbDuplicateWarnings = duplicateCheck.duplicateDates
                    .Select(d => $"Date {d:dd-MMM-yyyy} already exists in database (will be skipped)")
                    .ToList();

                result.Warnings.AddRange(dbDuplicateWarnings);

                return Ok(ApiResponse.Ok(new
                {
                    isValid = result.IsValid,
                    errors = result.Errors,
                    warnings = result.Warnings,
                    holidays = newHolidays,
                    totalRows = result.TotalRows,
                    validRows = newHolidays.Count,
                    duplicateInFileRows = result.DuplicateInFileRows,
                    duplicateInDbRows = duplicateCheck.duplicateCount,
                    newRowsToImport = newHolidays.Count
                }));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error($"Error processing Excel: {ex.Message}"));
            }
        }

        [HttpPost("import")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> ImportHolidays([FromBody] List<Holiday> holidays)
        {
            try
            {
                if (holidays == null || !holidays.Any())
                {
                    return BadRequest(ApiResponse.Error("No holidays to import"));
                }
                var count = await _holidayRepository.BulkInsert(holidays);

                if (count == 0)
                {
                    return BadRequest(ApiResponse.Error("All holidays already exist in database"));
                }

                return Ok(ApiResponse.Ok(count, $"Successfully imported {count} holidays"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpDelete("{id}")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var deleted = await _holidayRepository.Delete(id);
                if (!deleted)
                {
                    return NotFound(ApiResponse.Error("Holiday not found"));
                }

                return Ok(ApiResponse.Ok(null, "Holiday deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.Error(ex.Message));
            }
        }

        [HttpGet("download-template")]
        [Authorize(Roles = $"{RoleNames.HrAdmin}")]
        public IActionResult DownloadTemplate()
        {
            var fileBytes = _excelService.GenerateSampleTemplate();
            return File(fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Holiday_Template.xlsx");
        }
    }
}
