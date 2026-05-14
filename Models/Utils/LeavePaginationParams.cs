namespace HRMS.Models.Utils
{
    public class LeavePaginationParams : PaginationParams
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }
        public Guid? LeaveTypeId { get; set; }
    }
}
