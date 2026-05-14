using HRMS.Models;

namespace HRMS.Services
{
    public interface IApprovalWorkflowService
    {
        Task<ApprovalWorkflow> CreateProfileUpdateWorkflowAsync(Employee employee, ProfileUpdateRequest newData, IFormFileCollection files);
        Task<ApprovalWorkflow> CreateLeaveRequestWorkflowAsync(Employee employee, LeaveApplyRequest request);
        Task<bool> ApproveStepAsync(Guid workflowId, Guid approverId, string remarks);
        Task<bool> RejectStepAsync(Guid workflowId, Guid approverId, string remarks);
        Task<ApprovalWorkflow> GetWorkflowByIdAsync(Guid workflowId);
        Task<List<ApprovalWorkflow>> GetPendingApprovalsByApproverAsync(Guid approverId);
        Task<List<ApprovalWorkflow>> GetEmployeeWorkflowHistoryAsync(Guid employeeId);
        Task<bool> WorkflowExistsAsync(string entityType, Guid entityId);
    }
}
