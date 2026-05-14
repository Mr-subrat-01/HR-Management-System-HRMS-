namespace HRMS.Models.Utils
{
    public class BreadcrumbItem(string text, string? url = null, bool isActive = false)
    {
        public string Text { get; set; } = text;
        public string? Url { get; set; } = url;
        public bool IsActive { get; set; } = isActive;
    }
}
