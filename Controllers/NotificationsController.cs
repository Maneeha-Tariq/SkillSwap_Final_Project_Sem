using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly IRepository<Notification> _notifications;
        private readonly INotificationService _service;

        public NotificationsController(
            IRepository<Notification> notifications,
            INotificationService service)
        {
            _notifications = notifications;
            _service = service;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Index() => View(await GetItemsAsync());

        // Fetched by the page when a new notification arrives.
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> List() => PartialView("_NotificationList", await GetItemsAsync());

        private async Task<List<Notification>> GetItemsAsync()
        {
            var items = (await _notifications.FindAsync(new { UserId = CurrentUserId }))
                .OrderByDescending(n => n.CreatedAt)
                .ToList();
            return items;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendDemo()
        {
            await _service.NotifyAsync(CurrentUserId,
                "Welcome to SkillSwap! Your real-time notifications are working.", "/Skill");

            TempData["Success"] = "A real-time test notification was sent.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var notification = await _notifications.GetByIdAsync(id);

            if (notification == null || notification.UserId != CurrentUserId)
                return NotFound();

            notification.IsRead = true;
            await _notifications.UpdateAsync(notification);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var unread = await _notifications.FindAsync(new { UserId = CurrentUserId, IsRead = false });

            foreach (var notification in unread)
            {
                notification.IsRead = true;
                await _notifications.UpdateAsync(notification);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var notification = await _notifications.GetByIdAsync(id);

            if (notification == null || notification.UserId != CurrentUserId)
                return NotFound();

            await _notifications.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
