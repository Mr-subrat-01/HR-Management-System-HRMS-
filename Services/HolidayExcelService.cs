using ClosedXML.Excel;
using HRMS.Models;
using System.Drawing;

namespace HRMS.Services
{
    public class HolidayExcelService
    {
        public class ExcelValidationResult
        {
            public bool IsValid { get; set; }
            public List<string> Errors { get; set; } = new();
            public List<Holiday> Holidays { get; set; } = new();
            public int TotalRows { get; set; }
            public int ValidRows { get; set; }
            public List<string> Warnings { get; set; } = new();
            public int DuplicateInFileRows { get; set; } = 0;
        }

        public ExcelValidationResult ValidateAndParseExcel(Stream fileStream)
        {
            var result = new ExcelValidationResult();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = workbook.Worksheet(1);

                if (worksheet.IsEmpty())
                {
                    result.Errors.Add("Excel file is empty");
                    return result;
                }

                var header1 = worksheet.Cell(1, 1).Value.ToString()?.Trim();
                var header2 = worksheet.Cell(1, 2).Value.ToString()?.Trim();
                var header3 = worksheet.Cell(1, 3).Value.ToString()?.Trim();

                if (header1 != "Date" || header2 != "Holiday Name" || header3 != "Type")
                {
                    result.Errors.Add("Invalid headers. Expected: Date, Holiday Name, Type");
                    return result;
                }

                var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
                result.TotalRows = lastRow - 1;

                var seenDates = new HashSet<DateTime>();
                for (int row = 2; row <= lastRow; row++)
                {
                    var dateCell = worksheet.Cell(row, 1).Value;
                    var nameValue = worksheet.Cell(row, 2).Value.ToString()?.Trim();
                    var typeValue = worksheet.Cell(row, 3).Value.ToString()?.Trim();

                    if (dateCell.IsBlank && string.IsNullOrEmpty(nameValue) && string.IsNullOrEmpty(typeValue))
                        continue;

                    DateTime holidayDate;
                    try
                    {
                        if (dateCell.IsDateTime)
                        {
                            holidayDate = dateCell.GetDateTime();
                        }
                        else if (DateTime.TryParse(dateCell.ToString(), out var parsedDate))
                        {
                            holidayDate = parsedDate;
                        }
                        else
                        {
                            result.Errors.Add($"Row {row}: Invalid date format");
                            continue;
                        }
                    }
                    catch
                    {
                        result.Errors.Add($"Row {row}: Invalid date format");
                        continue;
                    }

                    if (string.IsNullOrEmpty(nameValue))
                    {
                        result.Errors.Add($"Row {row}: Holiday name is required");
                        continue;
                    }

                    var validTypes = new[] { "National", "Regional", "Company" };
                    if (string.IsNullOrEmpty(typeValue) || !validTypes.Contains(typeValue))
                    {
                        result.Errors.Add($"Row {row}: Type must be National, Regional, or Company");
                        continue;
                    }
                    if (seenDates.Contains(holidayDate.Date))
                    {
                        result.Warnings.Add($"Row {row}: Duplicate date {holidayDate.Date:dd-MMM-yyyy} found in file (skipped)");
                        result.DuplicateInFileRows++;
                        continue;
                    }

                    seenDates.Add(holidayDate.Date);
                    result.Holidays.Add(new Holiday
                    {
                        Id = Guid.NewGuid(),
                        HolidayDate = holidayDate.Date,
                        HolidayName = nameValue,
                        HolidayType = typeValue,
                        IsActive = true,
                        CreatedOn = DateTime.Now
                    });

                    result.ValidRows++;
                }

                result.IsValid = result.ValidRows > 0;

                if (result.ValidRows == 0 && result.Errors.Count == 0)
                {
                    result.Errors.Add("No valid data found in Excel file");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Error reading Excel file: {ex.Message}");
            }

            return result;
        }

        public byte[] GenerateSampleTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Holidays");

            worksheet.Cell(1, 1).Value = "Date";
            worksheet.Cell(1, 2).Value = "Holiday Name";
            worksheet.Cell(1, 3).Value = "Type";

            var headerRange = worksheet.Range("A1:C1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

            worksheet.Cell(2, 1).Value = new DateTime(2026, 1, 26);
            worksheet.Cell(2, 2).Value = "Republic Day";
            worksheet.Cell(2, 3).Value = "National";

            worksheet.Cell(3, 1).Value = new DateTime(2026, 4, 14);
            worksheet.Cell(3, 2).Value = "Ambedkar Jayanti";
            worksheet.Cell(3, 3).Value = "National";

            worksheet.Cell(4, 1).Value = new DateTime(2026, 5, 1);
            worksheet.Cell(4, 2).Value = "Labour Day";
            worksheet.Cell(4, 3).Value = "National";

            worksheet.Column(1).Style.DateFormat.Format = "dd-MM-yyyy";
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}