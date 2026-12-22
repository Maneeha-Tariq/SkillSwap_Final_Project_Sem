using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    // Skill-exchange requests: send, accept, decline and cancel.
    [Authorize]
    public class RequestsController : Controller
    {
        private readonly IRepository<ExchangeRequest> _requests;
        private readonly ISkillRepository _skills;
        private readonly IStudentDirectory _students;
        private readonly INotificationService _notifications;
        private readonly UserManager<ApplicationUser> _userManager;

        public RequestsController(
            IRepository<ExchangeRequest> requests,
            ISkillRepository skills,
            IStudentDirectory students,
            INotificationService notifications,
            UserManager<ApplicationUser> userManager)
        {
            _requests = requests;
            _skills = skills;
            _students = students;
            _notifications = notifications;
            _userManager = userManager;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private string CurrentName => User.FindFirstValue("FullName") ?? User.Identity?.Name ?? "A student";

        [HttpGet]
        public async Task<IActionResult> Index() => View(await BuildListsAsync());

        // Fetched by the page when SignalR reports a change, so statuses update without a reload.
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Lists() => PartialView("_RequestLists", await BuildListsAsync());

        private async Task<RequestsViewModel> BuildListsAsync()
        {
            var incoming = await _requests.FindAsync(new { ReceiverId = CurrentUserId });
            var outgoing = await _requests.FindAsync(new { SenderId = CurrentUserId });

            return new RequestsViewModel
            {
                Incoming = await BuildItemsAsync(incoming, r => r.SenderId),
                Outgoing = await BuildItemsAsync(outgoing, r => r.ReceiverId)
            };
        }

        [HttpGet]
        public async Task<IActionResult> Create(int skillId)
        {
            var skill = await GetRequestableSkillAsync(skillId);
            if (skill == null) return NotFound();

            return View(await BuildCreateModelAsync(skill, new RequestFormModel { SkillId = skillId }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] RequestFormModel form)
        {
            var skill = await GetRequestableSkillAsync(form.SkillId);
            if (skill == null) return NotFound();

            var offered = (await MyTeachSkillsAsync()).FirstOrDefault(s => s.SkillId == form.OfferedSkillId);
            if (form.OfferedSkillId != null && offered == null)
                ModelState.AddModelError("Form.OfferedSkillId", "Choose one of your own teaching skills.");

            var duplicates = await _requests.FindAsync(new
            {
                SenderId = CurrentUserId,
                form.SkillId,
                Status = RequestStatus.Pending
            });
            if (duplicates.Any())
                ModelState.AddModelError(string.Empty, "You already have a pending request for this skill.");

            if (!ModelState.IsValid || offered == null)
                return View(await BuildCreateModelAsync(skill, form));

            await _requests.AddAsync(new ExchangeRequest
            {
                SenderId = CurrentUserId,
                ReceiverId = skill.StudentId,
                SkillId = skill.SkillId,
                SkillTitle = skill.Title,
                OfferedSkillTitle = offered.Title,
                Message = form.Message.Trim(),
                Status = RequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

            await _notifications.NotifyAsync(skill.StudentId,
                $"{CurrentName} wants to learn \"{skill.Title}\" and offers \"{offered.Title}\".",
                "/Requests");

            TempData["Success"] = "Your exchange request was sent.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Respond(int id, bool accept)
        {
            // Only the receiver may answer a request.
            var request = await _requests.GetByIdAsync(id);
            if (request == null || request.ReceiverId != CurrentUserId) return NotFound();

            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request has already been closed.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = accept ? RequestStatus.Accepted : RequestStatus.Declined;
            request.RespondedAt = DateTime.UtcNow;
            await _requests.UpdateAsync(request);

            await _notifications.NotifyAsync(request.SenderId,
                $"{CurrentName} {request.Status.ToLowerInvariant()} your request for \"{request.SkillTitle}\".",
                "/Requests");

            TempData["Success"] = $"Request {request.Status.ToLowerInvariant()}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            // Only the sender may withdraw a request.
            var request = await _requests.GetByIdAsync(id);
            if (request == null || request.SenderId != CurrentUserId) return NotFound();

            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = RequestStatus.Cancelled;
            request.RespondedAt = DateTime.UtcNow;
            await _requests.UpdateAsync(request);

            await _notifications.NotifyAsync(request.ReceiverId,
                $"{CurrentName} cancelled the request for \"{request.SkillTitle}\".", "/Requests");

            TempData["Success"] = "Request cancelled.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Skill?> GetRequestableSkillAsync(int skillId)
        {
            var skill = await _skills.GetSkillById(skillId);
            return skill != null && skill.ListingType == SkillOptions.Teach && skill.StudentId != CurrentUserId
                ? skill
                : null;
        }

        private async Task<List<Skill>> MyTeachSkillsAsync() =>
            (await _skills.GetSkillsByStudent(CurrentUserId))
                .Where(s => s.ListingType == SkillOptions.Teach)
                .ToList();

        private async Task<RequestCreateViewModel> BuildCreateModelAsync(Skill skill, RequestFormModel form) =>
            new()
            {
                Form = form,
                Skill = skill,
                Owner = await _students.FindAsync(skill.StudentId),
                MyTeachSkills = await MyTeachSkillsAsync()
            };

        private async Task<List<RequestItem>> BuildItemsAsync(
            IEnumerable<ExchangeRequest> requests, Func<ExchangeRequest, string> otherId)
        {
            var items = new List<RequestItem>();

            foreach (var request in requests.OrderByDescending(r => r.CreatedAt))
            {
                // Email addresses are shared only after a request has been accepted.
                string? email = null;
                if (request.Status == RequestStatus.Accepted)
                    email = (await _userManager.FindByIdAsync(otherId(request)))?.Email;

                items.Add(new RequestItem
                {
                    Request = request,
                    OtherStudent = await _students.FindAsync(otherId(request)),
                    ContactEmail = email
                });
            }

            return items;
        }
    }
}
