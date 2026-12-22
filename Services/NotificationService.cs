using Microsoft.AspNetCore.SignalR;
using SkillSwap_Second_delieverable.Hubs;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public interface INotificationService
    {
        Task NotifyAsync(string userId, string message, string link);
        Task<int> GetUnreadCountAsync(string userId);
    }

    // Saves a notification first, then pushes it live to every open tab of that user.
    public class NotificationService : INotificationService
    {
        private readonly IRepository<Notification> _notifications;
        private readonly IHubContext<NotificationHub> _hub;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            IRepository<Notification> notifications,
            IHubContext<NotificationHub> hub,
            ILogger<NotificationService> logger)
        {
            _notifications = notifications;
            _hub = hub;
            _logger = logger;
        }

        public async Task NotifyAsync(string userId, string message, string link)
        {
            var notification = new Notification
            {
                UserId = userId,
                Message = message.Length > 500 ? message[..500] : message,
                Link = link,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            notification.NotificationId = await _notifications.AddAsync(notification);

            try
            {
                await _hub.Clients.Group(userId).SendAsync("ReceiveNotification", new
                {
                    notification.NotificationId,
                    notification.Message,
                    notification.Link,
                    UnreadCount = await GetUnreadCountAsync(userId)
                });
            }
            catch (Exception ex)
            {
                // The notification is already saved, so a failed live push must not fail the request.
                _logger.LogWarning(ex, "Could not push notification {Id}.", notification.NotificationId);
            }
        }

        public async Task<int> GetUnreadCountAsync(string userId) =>
            (await _notifications.FindAsync(new { UserId = userId, IsRead = false })).Count();
    }
}
