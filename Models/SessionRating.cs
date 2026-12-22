namespace SkillSwap_Second_delieverable.Models
{
    // Feedback one student leaves about the other after a completed session.
    public class SessionRating
    {
        public int RatingId { get; set; }
        public int SessionId { get; set; }
        public string RaterId { get; set; } = string.Empty;
        public string RateeId { get; set; } = string.Empty;
        public int Stars { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
