namespace SkillSwap_Second_delieverable.Models
{
    // One planned teaching/learning meeting between the two students of an accepted request.
    public class LearningSession
    {
        public int SessionId { get; set; }
        public int RequestId { get; set; }
        public string ProposedById { get; set; } = string.Empty;

        // Always stored in UTC.
        public DateTime ScheduledAt { get; set; }
        public int DurationMinutes { get; set; } = 60;
        public string Topic { get; set; } = string.Empty;
        public string? MeetingLink { get; set; }
        public string Status { get; set; } = SessionStatus.Proposed;
        public DateTime CreatedAt { get; set; }
    }

    public static class SessionStatus
    {
        public const string Proposed = "Proposed";
        public const string Scheduled = "Scheduled";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
    }
}
