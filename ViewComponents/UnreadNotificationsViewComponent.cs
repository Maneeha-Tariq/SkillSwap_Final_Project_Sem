using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.ViewComponents
{
    // Unread badge in the navbar. SignalR updates the same element live.
    public class UnreadNotificationsViewComponent : ViewComponent
    {
        private readonly INotificationService _notifications;

        public UnreadNotificationsViewComponent(INotificationService notifications)
        {
            _notifications = notifications;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            var count = string.IsNullOrEmpty(userId) ? 0 : await _notifications.GetUnreadCountAsync(userId);
            return View(count);
        }
    }
}
