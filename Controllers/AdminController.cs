using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Middleware;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    // Administrator area. The role check applies to every action in this controller.
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISkillRepository _skills;
        private readonly IRatingService _ratings;
        private readonly IAdminStatsService _stats;
        private readonly IStudentDirectory _students;
        private readonly INotificationService _notifications;
        private readonly IAdminService _admin;
        private readonly IRequestLog _requestLog;

        public AdminController(
            UserManager<ApplicationUser> userManager, ISkillRepository skills, IRatingService ratings,
            IAdminStatsService stats, IStudentDirectory students, INotificationService notifications, IAdminService admin, IRequestLog requestLog)
        {
            _userManager = userManager; _skills = skills; _ratings = ratings;
            _stats = stats; _students = students; _notifications = notifications; _admin = admin; _requestLog = requestLog;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Index() => View(await _stats.GetAsync());

        // Recent requests recorded by RequestLoggingMiddleware.
        [HttpGet]
        public IActionResult Activity() => View(_requestLog.Recent());

        // ---------- Users ----------

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var rows = new List<AdminUserRow>();
            foreach (var user in _userManager.Users.OrderBy(u => u.UserName).ToList())
            {
                var claims = await _userManager.GetClaimsAsync(user);
                rows.Add(new AdminUserRow
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    UserName = user.UserName ?? "",
                    Email = user.Email ?? "",
                    Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                    IsLocked = await _userManager.IsLockedOutAsync(user),
                    IsSelf = user.Id == CurrentUserId,
                    IsSuper = claims.Any(c => c.Type == AppClaims.AdminLevel && c.Value == AppClaims.SuperLevel)
                });
            }
            return View(rows);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId || await IsSuperAdminAsync(user))
            {
                TempData["Error"] = "You cannot block yourself or the main administrator.";
                return RedirectToAction(nameof(Users));
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            // A new security stamp ends the user's current login immediately.
            await _userManager.UpdateSecurityStampAsync(user);
            TempData["Success"] = $"{user.UserName} is blocked.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            TempData["Success"] = $"{user.UserName} can log in again.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var ok = await _admin.DeleteUserAsync(CurrentUserId, id);
            if (ok) _stats.Invalidate();
            TempData[ok ? "Success" : "Error"] = ok
                ? "User and all of their data were deleted."
                : "That account cannot be deleted (administrators and your own account are protected).";
            return RedirectToAction(nameof(Users));
        }

        // Only the main (claim-based) administrator may change who is an administrator.
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.SuperAdmin)]
        public async Task<IActionResult> SetAdmin(string id, bool admin)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId || await IsSuperAdminAsync(user))
            {
                TempData["Error"] = "The main administrator's role cannot be changed.";
                return RedirectToAction(nameof(Users));
            }

            if (admin)
            {
                await _userManager.AddToRoleAsync(user, AppRoles.Admin);
                TempData["Success"] = $"{user.UserName} is now an administrator.";
            }
            else
            {
                await _userManager.RemoveFromRoleAsync(user, AppRoles.Admin);
                TempData["Success"] = $"{user.UserName} is a student again.";
            }

            if ((await _userManager.GetRolesAsync(user)).Count == 0)
                await _userManager.AddToRoleAsync(user, AppRoles.Student);

            await _userManager.UpdateSecurityStampAsync(user);
            _stats.Invalidate();
            return RedirectToAction(nameof(Users));
        }

        private async Task<bool> IsSuperAdminAsync(ApplicationUser user) =>
            (await _userManager.GetClaimsAsync(user))
                .Any(c => c.Type == AppClaims.AdminLevel && c.Value == AppClaims.SuperLevel);

        // ---------- Skills ----------

        [HttpGet]
        public async Task<IActionResult> Skills()
        {
            var students = await _students.GetAllAsync();
            var rows = (await _skills.GetAllSkills())
                .Select(s => new AdminSkillRow(s, students.GetValueOrDefault(s.StudentId)?.FullName ?? "Unknown"))
                .ToList();
            return View(rows);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSkill(int id)
        {
            var skill = await _skills.GetSkillById(id);
            if (skill == null) return NotFound();

            await _skills.DeleteSkill(id);
            _stats.Invalidate();

            await _notifications.NotifyAsync(skill.StudentId,
                $"An administrator removed your listing \"{skill.Title}\" because it broke the community rules.", "/Skill/MySkills");

            TempData["Success"] = "Listing removed and the owner was notified.";
            return RedirectToAction(nameof(Skills));
        }

        // ---------- Ratings ----------

        [HttpGet]
        public async Task<IActionResult> Ratings()
        {
            var students = await _students.GetAllAsync();
            string Name(string id) => students.GetValueOrDefault(id)?.FullName ?? "Unknown";

            var rows = (await _ratings.GetAllAsync())
                .Select(r => new AdminRatingRow(r, Name(r.RaterId), Name(r.RateeId)))
                .ToList();
            return View(rows);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRating(int id)
        {
            await _ratings.DeleteAsync(id);
            _stats.Invalidate();
            TempData["Success"] = "Rating removed.";
            return RedirectToAction(nameof(Ratings));
        }
    }
}
