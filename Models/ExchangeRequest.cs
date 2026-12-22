namespace SkillSwap_Second_delieverable.Models
{
    public class ExchangeRequest
    {
        public int RequestId { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string ReceiverId { get; set; } = string.Empty;
        public int SkillId { get; set; }

        // Titles are copied so the history stays readable if a listing is later removed.
        public string SkillTitle { get; set; } = string.Empty;
        public string OfferedSkillTitle { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = RequestStatus.Pending;
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
    }

    public static class RequestStatus
    {
        public const string Pending = "Pending";
        public const string Accepted = "Accepted";
        public const string Declined = "Declined";
        public const string Cancelled = "Cancelled";
    }
}
