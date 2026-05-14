using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class ApprovalWorkflowRepository : IApprovalWorkflowRepository
    {
        private readonly AppDbContext _context;

        public ApprovalWorkflowRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<bool> WorkflowExistsAsync(string entityType, Guid entityId)
        {
            return await _context.ApprovalWorkflows
                .AnyAsync(w =>
                    w.EntityType == entityType &&
                    w.EntityId == entityId &&
                    w.CurrentStatus == "Pending"
                );
        }

        public async Task CreateWorkflowAsync(ApprovalWorkflow workflow)
        {
            await _context.ApprovalWorkflows.AddAsync(workflow);
            await _context.SaveChangesAsync();
        }

        public async Task<ApprovalWorkflow?> GetWorkflowByIdAsync(Guid workflowId)
        {
            return await _context.ApprovalWorkflows
                .Include(w => w.ApprovalSteps)
                    .ThenInclude(s => s.Approver)
                .FirstOrDefaultAsync(w => w.Id == workflowId);
        }

        public async Task<ApprovalWorkflow?> GetWorkflowWithDetailsAsync(Guid workflowId)
        {
            return await _context.ApprovalWorkflows
                .Include(w => w.ApprovalSteps)
                    .ThenInclude(s => s.Approver)
                        .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(w => w.Id == workflowId);
        }

        public async Task UpdateWorkflowAsync(ApprovalWorkflow workflow)
        {
            _context.ApprovalWorkflows.Update(workflow);
            await _context.SaveChangesAsync();
        }

        public async Task<List<ApprovalWorkflow>> GetPendingApprovalsByApproverAsync(Guid approverId)
        {
            var workflowIds = await _context.ApprovalSteps
                .Where(s =>
                    s.ApproverId == approverId &&
                    s.Status == "Pending" &&
                    !_context.ApprovalSteps.Any(prev =>
                        prev.WorkflowId == s.WorkflowId &&
                        prev.StepNumber < s.StepNumber &&
                        prev.Status == "Pending"
                    )
                )
                .Select(s => s.WorkflowId)
                .Distinct()
                .ToListAsync();

            return await _context.ApprovalWorkflows
                .Where(w => workflowIds.Contains(w.Id))
                .Include(w => w.ApprovalSteps)
                    .ThenInclude(s => s.Approver)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();
        }

        public async Task<List<ApprovalWorkflow>> GetWorkflowsByEmployeeIdAsync(Guid employeeId)
        {
            return await _context.ApprovalWorkflows
                .Include(w => w.ApprovalSteps
                    .OrderBy(s => s.StepNumber))
                    .ThenInclude(s => s.Approver)
                .Where(w => w.EntityId == employeeId)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();
             
        }

        public async Task<List<ApprovalWorkflow>> GetAllWorkflowsByStatusAsync(string status)
        {
            return await _context.ApprovalWorkflows
                .Include(w => w.ApprovalSteps)
                    .ThenInclude(s => s.Approver)
                .Where(w => w.CurrentStatus == status)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();
        }

        public async Task<List<ApprovalWorkflow>> GetWorkflowsByEntityTypeAsync(string entityType)
        {
            return await _context.ApprovalWorkflows
                .Include(w => w.ApprovalSteps)
                    .ThenInclude(s => s.Approver)
                .Where(w => w.EntityType == entityType)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> HasPendingWorkflowAsync(Guid employeeId, string entityType)
        {
            return await _context.ApprovalWorkflows
                .AnyAsync(w =>
                    w.EntityId == employeeId &&
                    w.EntityType == entityType &&
                    w.CurrentStatus == "Pending"
                );
        }

        public async Task<int> GetPendingApprovalsCountAsync(Guid approverId)
        {
            return await _context.ApprovalSteps
                .Where(s =>
                    s.ApproverId == approverId &&
                    s.Status == "Pending" &&
                    !_context.ApprovalSteps.Any(prev =>
                        prev.WorkflowId == s.WorkflowId &&
                        prev.StepNumber < s.StepNumber &&
                        prev.Status == "Pending"
                    )
                )
                .Select(s => s.WorkflowId)
                .Distinct()
                .CountAsync();
        }

    }
}
