using HRMS.Models.Utils;
using HRMS.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Controllers.Api
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationApiController : CommonDataController
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationApiController(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var count = await _notificationRepository.GetUnreadCount(CurrentUserId);
            return Ok(ApiResponse.Ok(count, "Unread count retrieved"));
        }
        [HttpGet("recent")]
        public async Task<IActionResult> GetRecent([FromQuery] int count = 10)
        {
            var notifications = await _notificationRepository.GetRecent(CurrentUserId, count);

            var response = notifications.Select(n => new
            {
                id = n.Id,
                message = n.Message,
                isRead = n.IsRead,
                createdOn = n.CreatedOn,
                relatedEntity = n.RelatedEntity,
                relatedEntityId = n.RelatedEntityId
            });
            return Ok(ApiResponse.Ok(response, "Notifications retrieved"));
        }
        [HttpPost("mark-as-read")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead([FromForm] Guid notificationId)
        {
            await _notificationRepository.MarkAsRead(notificationId);
            return Ok(ApiResponse.Ok(null, "Marked as read"));
        }
        [HttpPost("mark-all-as-read")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
        {
            await _notificationRepository.MarkAllAsRead(CurrentUserId);
            return Ok(ApiResponse.Ok(null, "All notifications marked as read"));
        }
        [HttpGet("all")]
        public async Task<IActionResult> GetAll()
        {
            var notifications = await _notificationRepository.GetByUserId(CurrentUserId);
            return Ok(ApiResponse.Ok(notifications, "All notifications retrieved"));
        }
        [HttpPost("delete")]
        public async Task<IActionResult> Delete([FromForm] Guid notificationId)
        {
            await _notificationRepository.Delete(notificationId);
            return Ok(ApiResponse.Ok(null, "Notification deleted successfully!"));
        }
        [HttpPost("clear-all")]
        public async Task<IActionResult> ClearAll()
        {
            await _notificationRepository.DeleteByUserId(CurrentUserId);
            return Ok(ApiResponse.Ok(null, "All notifications cleared successfully!"));
        }
    }
}
