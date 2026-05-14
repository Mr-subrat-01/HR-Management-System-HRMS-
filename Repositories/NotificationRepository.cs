using HRMS.Data;
using HRMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly AppDbContext _context;
        public NotificationRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task Create(Notification notification)
        {
            try
            {
                await _context.notifications.AddAsync(notification);
                await _context.SaveChangesAsync();
            }
            catch(Exception)
            {
                throw;
            }
        }

        public async Task CreateBulk(List<Notification> notifications)
        {
            try
            {
                await _context.notifications.AddRangeAsync(notifications);
                await _context.SaveChangesAsync();
            }
            catch(Exception)
            {
                throw;
            }
        }

        public async Task Delete(Guid notificationId)
        {
            try
            {
                await _context.notifications.Where(n=>n.Id == notificationId).ExecuteDeleteAsync();
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task DeleteByUserId(Guid userId)
        {
            try
            {
                await _context.notifications.Where(n => n.ToUserId == userId).ExecuteDeleteAsync();
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<Notification?> GetById(Guid id)
        {
            try { 
                return await _context.notifications
                 .Include(n => n.ToUser)
                 .FirstOrDefaultAsync(n => n.Id == id);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Notification>> GetByUserId(Guid userId)
        {
            try { 
                return await _context.notifications
                    .Where(n => n.ToUserId == userId)
                    .OrderByDescending(n => n.CreatedOn)
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Notification>> GetRecent(Guid userId, int count = 10)
        {
            try { 
                return await _context.notifications
                    .Where(n => n.ToUserId == userId)
                    .OrderByDescending(n => n.CreatedOn)
                    .Take(count)
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Notification>> GetUnreadByUserId(Guid userId)
        {
            try
            {
                return await _context.notifications
                    .Where(n => n.ToUserId == userId && !n.IsRead)
                    .OrderByDescending(n => n.CreatedOn)
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }
        public async Task<int> GetUnreadCount(Guid userId)
        {
            try { 
                return await _context.notifications
                .CountAsync(n => n.ToUserId == userId && !n.IsRead);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task MarkAllAsRead(Guid userId)
        {
            try { 
                var unreadNotifications = await _context.notifications
                    .Where(n => n.ToUserId == userId && !n.IsRead)
                    .ToListAsync();
                foreach (var notification in unreadNotifications)
                {
                    notification.IsRead = true;
                }
                _context.notifications.UpdateRange(unreadNotifications);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task MarkAsRead(Guid notificationId)
        {
            try
            {
                var notification = await _context.notifications.FindAsync(notificationId);

                if (notification != null && !notification.IsRead)
                {
                    notification.IsRead = true;
                    _context.notifications.Update(notification);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}
