using HRMS.Models;
using System.Reflection;

namespace HRMS.Services
{
    public class DocumentUploadService : IDocumentUploadService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;

        public DocumentUploadService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<Dictionary<string, string>> UploadDocumentsAsync(
            Guid employeeId,
            IFormFileCollection files,
            string folderType = "permanent")
        {
            var uploadedPaths = new Dictionary<string, string>();

            var folder = folderType == "temp"
                ? Path.Combine(_webHostEnvironment.WebRootPath, "temp", employeeId.ToString())
                : Path.Combine(_webHostEnvironment.WebRootPath, "employeedocs", employeeId.ToString());

            Directory.CreateDirectory(folder);

            foreach (var file in files)
            {
                if (file.Length > 0)
                {
                    if (file.Length > 5 * 1024 * 1024)
                        throw new Exception($"{file.Name} file size exceeds 5MB");

                    var extension = Path.GetExtension(file.FileName);
                    var fileName = $"{file.Name.ToLower()}_{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var relativePath = folderType == "temp"
                        ? $"/temp/{employeeId}/{fileName}"
                        : $"/employeedocs/{employeeId}/{fileName}";

                    uploadedPaths[file.Name] = relativePath;
                }
            }

            return uploadedPaths;
        }

        public async Task UpdateEmployeeDocumentPathsAsync(Employee employee, Dictionary<string, string> uploadedPaths)
        {
            if (uploadedPaths == null || !uploadedPaths.Any())
                return;

            var employeeType = typeof(Employee);

            foreach (var doc in uploadedPaths)
            {
                var propertyName = $"{doc.Key}";
                var property = employeeType.GetProperty(doc.Key,BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (property != null)
                {
                    // Delete old file
                    var oldPath = property.GetValue(employee) as string;
                    await DeleteFileAsync(oldPath);

                    // Set new path
                    property.SetValue(employee, doc.Value);
                }
            }

            await Task.CompletedTask;
        }

        public async Task DeleteOldEmployeeDocumentsAsync(Employee employee)
        {
            var employeeType = typeof(Employee);

            var pathProperties = employeeType.GetProperties()
                .Where(p => p.Name.EndsWith("Path") && p.PropertyType == typeof(string));

            foreach (var property in pathProperties)
            {
                var oldPath = property.GetValue(employee) as string;
                await DeleteFileAsync(oldPath);
            }
        }

        public async Task MoveDocumentsFromTempToPermanentAsync(Guid employeeId, Dictionary<string, string> tempPaths)
        {
            var permanentFolder = Path.Combine(_webHostEnvironment.WebRootPath, "employeedocs", employeeId.ToString());
            Directory.CreateDirectory(permanentFolder);

            foreach (var tempPath in tempPaths)
            {
                if (string.IsNullOrEmpty(tempPath.Value)) continue;

                var tempFilePath = Path.Combine(_webHostEnvironment.WebRootPath, tempPath.Value.TrimStart('/'));

                if (File.Exists(tempFilePath))
                {
                    var fileName = Path.GetFileName(tempFilePath);
                    var permanentPath = Path.Combine(permanentFolder, fileName);

                    File.Move(tempFilePath, permanentPath, true);
                }
            }

            // Delete temp folder
            await DeleteTempFolderAsync(employeeId);
        }

        public async Task DeleteTempFolderAsync(Guid employeeId)
        {
            var tempFolder = Path.Combine(_webHostEnvironment.WebRootPath, "temp", employeeId.ToString());

            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }

            await Task.CompletedTask;
        }

        private async Task DeleteFileAsync(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, filePath.TrimStart('/'));

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            await Task.CompletedTask;
        }
    }
}
