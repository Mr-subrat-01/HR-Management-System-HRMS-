namespace HRMS.Models.Utils
{
    public class AttendancePaginationParams : PaginationParams
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }
    }
}
