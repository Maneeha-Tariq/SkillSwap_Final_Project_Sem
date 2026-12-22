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
    // Session scheduling and tracking, plus ratings after a session is completed.
    [Authorize]
    public class SessionsController : Controller
    {
        private readonly IRepository<LearningSession> _sessions;
        private readonly IRepository<ExchangeRequest> _requests;
        private readonly IStudentDirectory _students;
        private readonly INotificationService _notifications;
        private readonly IRatingService _ratings;
        private readonly UserManager<ApplicationUser> _userManager;

        public SessionsController(
            IRepository<LearningSession> sessions,
            IRepository<ExchangeRequest> requests,
            IStudentDirectory students,
            INotificationService notifications,
            IRatingService ratings,
            UserManager<ApplicationUser> userManager)
        {
            _sessions = sessions;
            _requests = requests;
            _students = students;
            _notifications = notifications;
            _ratings = ratings;
            _userManager = userManager;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private string CurrentName => User.FindFirstValue("FullName") ?? User.Identity?.Name ?? "A student";

        [HttpGet]
        public async Task<IActionResult> Index() => View(await BuildAsync());

        // Fetched by the page when SignalR reports a change, so the status updates without a reload.
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Lists() => PartialView("_SessionLists", await BuildAsync());

        // In-app audio/video call for a confirmed session (WebRTC, signaled through CallHub).
        [HttpGet]
        public async Task<IActionResult> Call(int id)
        {
            var session = await _sessions.GetByIdAsync(id);
            var request = session == null ? null : await _requests.GetByIdAsync(session.RequestId);
            if (session == null || request == null || !SessionRules.IsParticipant(request, CurrentUserId))
                return NotFound();

            if (!SessionRules.CanJoinCall(session, CurrentUserId, request, DateTime.UtcNow))
            {
                TempData["Error"] = session.Status == SessionStatus.Scheduled
                    ? "The call room opens 15 minutes before the session starts."
                    : "Calls are only available for confirmed sessions.";
                return RedirectToAction(nameof(Index));
            }

            return View(new SessionItem
            {
                Session = session,
                Request = request,
                Other = await _students.FindAsync(SessionRules.OtherParty(request, CurrentUserId)),
                ProposedByMe = session.ProposedById == CurrentUserId
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(int requestId)
        {
            var request = await GetMyAcceptedRequestAsync(requestId);
            if (request == null) return NotFound();

            return View(await BuildCreateAsync(request, new SessionFormModel
            {
                RequestId = requestId,
                Topic = request.SkillTitle
            }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] SessionFormModel form)
        {
            var request = await GetMyAcceptedRequestAsync(form.RequestId);
            if (request == null) return NotFound();

            // The browser sends local time plus its offset; the database always stores UTC.
            var scheduledUtc = (form.When ?? DateTime.MinValue).AddMinutes(form.TimezoneOffset);

            if (ModelState.IsValid)
            {
                var error = SessionRules.ValidateProposal(request, CurrentUserId, scheduledUtc,
                    form.DurationMinutes, DateTime.UtcNow);
                if (error != null) ModelState.AddModelError(string.Empty, error);
            }

            if (!ModelState.IsValid)
                return View(await BuildCreateAsync(request, form));

            var link = string.IsNullOrWhiteSpace(form.MeetingLink) ? null : form.MeetingLink.Trim();
            // Only web links are allowed so a "javascript:" address can never be rendered as a link.
            if (link != null && !(Uri.TryCreate(link, UriKind.Absolute, out var uri) &&
                                  (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            {
                ModelState.AddModelError("Form.MeetingLink", "Enter a link that starts with http:// or https://");
                return View(await BuildCreateAsync(request, form));
            }

            await _sessions.AddAsync(new LearningSession
            {
                RequestId = request.RequestId,
                ProposedById = CurrentUserId,
                ScheduledAt = scheduledUtc,
                DurationMinutes = form.DurationMinutes,
                Topic = form.Topic.Trim(),
                MeetingLink = link,
                Status = SessionStatus.Proposed,
                CreatedAt = DateTime.UtcNow
            });

            await _notifications.NotifyAsync(SessionRules.OtherParty(request, CurrentUserId),
                $"{CurrentName} proposed a session on \"{form.Topic.Trim()}\". Please confirm or cancel it.", "/Sessions");

            TempData["Success"] = "Session proposed. The other student has been asked to confirm.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id) =>
            await ChangeAsync(id, SessionStatus.Scheduled,
                (s, r) => SessionRules.CanConfirm(s, CurrentUserId, r),
                "confirmed", "Session confirmed.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id) =>
            await ChangeAsync(id, SessionStatus.Cancelled,
                (s, r) => SessionRules.CanCancel(s, CurrentUserId, r),
                "cancelled", "Session cancelled.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id) =>
            await ChangeAsync(id, SessionStatus.Completed,
                (s, r) => SessionRules.CanComplete(s, CurrentUserId, r, DateTime.UtcNow),
                "marked as completed", "Session marked as completed. You can now rate it.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(int id, int stars, string? comment)
        {
            var session = await _sessions.GetByIdAsync(id);
            var request = session == null ? null : await _requests.GetByIdAsync(session.RequestId);
            if (session == null || request == null || !SessionRules.IsParticipant(request, CurrentUserId))
                return NotFound();

            comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (comment is { Length: > 500 }) comment = comment[..500];

            var error = SessionRules.ValidateRating(session, request, CurrentUserId, stars,
                await _ratings.HasRatedAsync(id, CurrentUserId));
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Index));
            }

            var ratee = SessionRules.OtherParty(request, CurrentUserId);
            await _ratings.AddAsync(new SessionRating
            {
                SessionId = id,
                RaterId = CurrentUserId,
                RateeId = ratee,
                Stars = stars,
                Comment = comment
            });

            await _notifications.NotifyAsync(ratee,
                $"{CurrentName} rated your session \"{session.Topic}\" {stars}/5.", $"/Students/Details/{ratee}");

            TempData["Success"] = "Thanks for your feedback.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> ChangeAsync(int id, string newStatus,
            Func<LearningSession, ExchangeRequest, bool> allowed, string verb, string successMessage)
        {
            var session = await _sessions.GetByIdAsync(id);
            var request = session == null ? null : await _requests.GetByIdAsync(session.RequestId);
            // Anyone who is not part of the exchange gets "not found" so session ids cannot be probed.
            if (session == null || request == null || !SessionRules.IsParticipant(request, CurrentUserId))
                return NotFound();

            if (!allowed(session, request))
            {
                TempData["Error"] = "That is not possible for this session right now.";
                return RedirectToAction(nameof(Index));
            }

            session.Status = newStatus;
            await _sessions.UpdateAsync(session);

            await _notifications.NotifyAsync(SessionRules.OtherParty(request, CurrentUserId),
                $"{CurrentName} {verb} the session \"{session.Topic}\".", "/Sessions");

            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Index));
        }

        private async Task<ExchangeRequest?> GetMyAcceptedRequestAsync(int requestId)
        {
            var request = await _requests.GetByIdAsync(requestId);
            return request != null && request.Status == RequestStatus.Accepted &&
                   SessionRules.IsParticipant(request, CurrentUserId)
                ? request
                : null;
        }

        private async Task<SessionCreateViewModel> BuildCreateAsync(ExchangeRequest request, SessionFormModel form) =>
            new()
            {
                Form = form,
                Request = request,
                Other = await _students.FindAsync(SessionRules.OtherParty(request, CurrentUserId))
            };

        private async Task<SessionsViewModel> BuildAsync()
        {
            var me = CurrentUserId;
            var myRequests = (await _requests.FindAsync(new { SenderId = me }))
                .Concat(await _requests.FindAsync(new { ReceiverId = me }))
                .DistinctBy(r => r.RequestId)
                .ToDictionary(r => r.RequestId);

            var allSessions = new List<LearningSession>();
            foreach (var request in myRequests.Values)
                allSessions.AddRange(await _sessions.FindAsync(new { RequestId = request.RequestId }));

            var now = DateTime.UtcNow;
            var items = new List<SessionItem>();
            foreach (var session in allSessions)
            {
                var request = myRequests[session.RequestId];
                var other = SessionRules.OtherParty(request, me);
                var mine = session.Status == SessionStatus.Completed
                    ? (await _ratings.GetForUserAsync(other)).FirstOrDefault(r => r.SessionId == session.SessionId && r.RaterId == me)
                    : null;

                items.Add(new SessionItem
                {
                    Session = session,
                    Request = request,
                    Other = await _students.FindAsync(other),
                    ProposedByMe = session.ProposedById == me,
                    CanConfirm = SessionRules.CanConfirm(session, me, request),
                    CanCancel = SessionRules.CanCancel(session, me, request),
                    CanComplete = SessionRules.CanComplete(session, me, request, now),
                    CanCall = SessionRules.CanJoinCall(session, me, request, now),
                    CanRate = session.Status == SessionStatus.Completed && mine == null,
                    MyRating = mine,
                    // Contact details are shared only for a confirmed or finished session.
                    ContactEmail = session.Status is SessionStatus.Scheduled or SessionStatus.Completed
                        ? (await _userManager.FindByIdAsync(other))?.Email
                        : null
                });
            }

            var readyToPlan = new List<RequestItem>();
            foreach (var request in myRequests.Values.Where(r => r.Status == RequestStatus.Accepted)
                         .OrderByDescending(r => r.CreatedAt))
            {
                readyToPlan.Add(new RequestItem
                {
                    Request = request,
                    OtherStudent = await _students.FindAsync(SessionRules.OtherParty(request, me))
                });
            }

            bool IsOpen(SessionItem i) => i.Session.Status is SessionStatus.Proposed or SessionStatus.Scheduled;

            return new SessionsViewModel
            {
                Upcoming = items.Where(IsOpen).OrderBy(i => i.Session.ScheduledAt).ToList(),
                Past = items.Where(i => !IsOpen(i)).OrderByDescending(i => i.Session.ScheduledAt).ToList(),
                ReadyToPlan = readyToPlan
            };
        }
    }
}
