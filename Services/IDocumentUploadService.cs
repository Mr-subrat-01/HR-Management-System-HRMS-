using HRMS.Models;

namespace HRMS.Services
{
    public interface IDocumentUploadService
    {
        Task<Dictionary<string, string>> UploadDocumentsAsync(Guid employeeId, IFormFileCollection files, string folderType = "permanent");
        Task UpdateEmployeeDocumentPathsAsync(Employee employee, Dictionary<string, string> uploadedPaths);
        Task DeleteOldEmployeeDocumentsAsync(Employee employee);
        Task MoveDocumentsFromTempToPermanentAsync(Guid employeeId, Dictionary<string, string> tempPaths);
        Task DeleteTempFolderAsync(Guid employeeId);
    }
}
