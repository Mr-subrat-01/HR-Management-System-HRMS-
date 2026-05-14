using HRMS.Models;

namespace HRMS.Repositories
{
    public interface INotificationRepository
    {
        Task Create(Notification notification);
        Task CreateBulk(List<Notification> notifications);

        Task<Notification?> GetById(Guid id);
        Task<List<Notification>> GetByUserId(Guid userId);
        Task<List<Notification>> GetUnreadByUserId(Guid userId);
        Task<int> GetUnreadCount(Guid userId);
        Task<List<Notification>> GetRecent(Guid userId, int count = 10);

        // Update
        Task MarkAsRead(Guid notificationId);
        Task MarkAllAsRead(Guid userId);

        // Delete
        Task Delete(Guid notificationId);
        Task DeleteByUserId(Guid userId);
    }
}
