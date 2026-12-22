using System.ComponentModel.DataAnnotations;
using SkillSwap_Second_delieverable.Services;
using SkillSwap_Second_delieverable.Models;

namespace SkillSwap_Second_delieverable.Models.ViewModels
{
    public class SkillCard
    {
        public required Skill Skill { get; init; }
        public StudentSummary? Student { get; init; }
        public bool IsOwner { get; init; }
        public bool InLearningPlan { get; init; }
    }

    public class SkillFilter
    {
        public string? SearchTerm { get; set; }
        public string? Category { get; set; }
        public string? Level { get; set; }
        public string? Department { get; set; }
        public string? ListingType { get; set; }
        public string? Availability { get; set; }
    }

    public class ExploreViewModel
    {
        public SkillFilter Filter { get; init; } = new();
        public List<SkillCard> Skills { get; init; } = new();
        public List<string> Departments { get; init; } = new();
    }

    public class SkillDetailsViewModel
    {
        public required Skill Skill { get; init; }
        public StudentSummary? Student { get; init; }
        public bool IsOwner { get; init; }
        public bool InLearningPlan { get; init; }
    }

    public class ProfileViewModel
    {
        public required ProfileFormModel Form { get; init; }
        public string Email { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
        public int TeachCount { get; init; }
        public int LearnCount { get; init; }
    }

    public class StudentProfileViewModel
    {
        public required StudentSummary Student { get; init; }
        public List<Skill> Teaches { get; init; } = new();
        public List<Skill> WantsToLearn { get; init; } = new();
        public List<int> PlanIds { get; init; } = new();
        public List<string> Availability { get; init; } = new();
        public bool IsSelf { get; init; }
        public RatingSummary Rating { get; init; } = new(0, 0);
        public List<ReviewItem> Reviews { get; init; } = new();
    }

    public record ReviewItem(string RaterName, int Stars, string? Comment, DateTime CreatedAt);

    public class SessionFormModel
    {
        public int RequestId { get; set; }

        [Required, StringLength(100, MinimumLength = 3)]
        [Display(Name = "What will you cover?")]
        public string Topic { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a date and time.")]
        [Display(Name = "Date and time")]
        public DateTime? When { get; set; }

        // Minutes between UTC and the user's local time (JavaScript getTimezoneOffset); 0 without JavaScript.
        public int TimezoneOffset { get; set; }

        [Range(SessionRules.MinDuration, SessionRules.MaxDuration)]
        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; } = 60;

        [StringLength(300), Url(ErrorMessage = "Enter a full link such as https://meet.google.com/...")]
        [Display(Name = "Meeting link (optional)")]
        public string? MeetingLink { get; set; }
    }

    public class SessionCreateViewModel
    {
        public required SessionFormModel Form { get; init; }
        public required ExchangeRequest Request { get; init; }
        public StudentSummary? Other { get; init; }
    }

    public class SessionItem
    {
        public required LearningSession Session { get; init; }
        public required ExchangeRequest Request { get; init; }
        public StudentSummary? Other { get; init; }
        public bool ProposedByMe { get; init; }
        public bool CanConfirm { get; init; }
        public bool CanCancel { get; init; }
        public bool CanComplete { get; init; }
        public bool CanCall { get; init; }
        public bool CanRate { get; init; }
        public SessionRating? MyRating { get; init; }
        public string? ContactEmail { get; init; }
    }

    public class SessionsViewModel
    {
        public List<SessionItem> Upcoming { get; init; } = new();
        public List<SessionItem> Past { get; init; } = new();
        public List<RequestItem> ReadyToPlan { get; init; } = new();
    }

    public class AdminUserRow
    {
        public required string Id { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string UserName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public List<string> Roles { get; init; } = new();
        public bool IsLocked { get; init; }
        public bool IsSelf { get; init; }
        public bool IsSuper { get; init; }
        public bool IsAdmin => Roles.Contains(AppRoles.Admin);
    }

    public record AdminSkillRow(Skill Skill, string OwnerName);
    public record AdminRatingRow(SessionRating Rating, string RaterName, string RateeName);

    public class RequestFormModel
    {
        public int SkillId { get; set; }

        [Required(ErrorMessage = "Choose the skill you will offer in return.")]
        [Display(Name = "Skill you offer in return")]
        public int? OfferedSkillId { get; set; }

        [Required, StringLength(500, MinimumLength = 5)]
        [Display(Name = "Short message")]
        public string Message { get; set; } = string.Empty;
    }

    public class RequestCreateViewModel
    {
        public required RequestFormModel Form { get; init; }
        public required Skill Skill { get; init; }
        public StudentSummary? Owner { get; init; }
        public List<Skill> MyTeachSkills { get; init; } = new();
    }

    public class RequestItem
    {
        public required ExchangeRequest Request { get; init; }
        public StudentSummary? OtherStudent { get; init; }
        public string? ContactEmail { get; init; }
    }

    public class RequestsViewModel
    {
        public List<RequestItem> Incoming { get; init; } = new();
        public List<RequestItem> Outgoing { get; init; } = new();
    }

    // Offered is the skill being taught, Wanted is the learning wish it satisfies.
    public record SkillPair(Skill Wanted, Skill Offered, int SubjectPoints, bool LevelOk);

    public class PartnerMatch
    {
        public required StudentSummary Student { get; init; }
        public int Score { get; init; }
        public required SkillPair Best { get; init; }
        public List<Skill> OtherSkills { get; init; } = new();
        public SkillPair? Mutual { get; init; }
        public List<string> SharedSlots { get; init; } = new();
    }

    public class MatchesViewModel
    {
        public int WantedCount { get; init; }
        public int OfferedCount { get; init; }
        public bool HasAvailability { get; init; }
        public List<PartnerMatch> Matches { get; init; } = new();
    }

    public record PlanButton(int SkillId, bool InPlan);

    public record SiteStats(int Students, int SkillsOffered, int Categories);
}
