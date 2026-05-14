using HRMS.Models;

namespace HRMS.Repositories
{
    public interface IApprovalWorkflowRepository
    {
        Task<bool> WorkflowExistsAsync(string entityType, Guid entityId);
        Task CreateWorkflowAsync(ApprovalWorkflow workflow);
        Task<ApprovalWorkflow?> GetWorkflowByIdAsync(Guid workflowId);
        Task UpdateWorkflowAsync(ApprovalWorkflow workflow);
        Task<List<ApprovalWorkflow>> GetPendingApprovalsByApproverAsync(Guid approverId);
        Task<List<ApprovalWorkflow>> GetWorkflowsByEmployeeIdAsync(Guid employeeId);
        Task<List<ApprovalWorkflow>> GetAllWorkflowsByStatusAsync(string status);
        Task<List<ApprovalWorkflow>> GetWorkflowsByEntityTypeAsync(string entityType);
        Task<ApprovalWorkflow?> GetWorkflowWithDetailsAsync(Guid workflowId);
        Task<bool> HasPendingWorkflowAsync(Guid employeeId, string entityType);
        Task<int> GetPendingApprovalsCountAsync(Guid approverId);
    }
}
