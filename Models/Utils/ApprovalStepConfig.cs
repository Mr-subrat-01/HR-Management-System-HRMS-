namespace HRMS.Models.Utils
{
    public class ApprovalStepConfig
    {
        public Guid ApproverId { get; set; }
        public string ApproverRole { get; set; }
        public int StepNumber { get; set; }
    }
}
