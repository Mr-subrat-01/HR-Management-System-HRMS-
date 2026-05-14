namespace HRMS.Models
{
    public class LeaveBalance
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public decimal OpeningBalance  { get; set; }
        public string FinancialYear { get; set; }
        public decimal Used { get; set; }
        public decimal RemainingDays { get; set; }
        public virtual Employee Employee { get; set; }
        public virtual LeaveType LeaveType { get; set; }
    }

    public class LeaveBalanceAllocationRequest
    {
        public Guid LeaveTypeId { get; set; }
        public decimal OpeningBalance { get; set; }
        public string FinancialYear { get; set; }
    }
}
