using SkillSwap_Second_delieverable.Models;

namespace SkillSwap_Second_delieverable.Services
{
    // Pure business rules for sessions and ratings. No database or web types, so they are easy to unit test.
    public static class SessionRules
    {
        public const int MinDuration = 15;
        public const int MaxDuration = 240;
        public static readonly TimeSpan MinLeadTime = TimeSpan.FromMinutes(5);

        public static bool IsParticipant(ExchangeRequest request, string userId) =>
            request.SenderId == userId || request.ReceiverId == userId;

        public static string OtherParty(ExchangeRequest request, string userId) =>
            request.SenderId == userId ? request.ReceiverId : request.SenderId;

        // Returns null when the proposal is valid, otherwise a message for the user.
        public static string? ValidateProposal(ExchangeRequest request, string userId,
            DateTime scheduledUtc, int durationMinutes, DateTime nowUtc)
        {
            if (!IsParticipant(request, userId)) return "You are not part of this exchange.";
            if (request.Status != RequestStatus.Accepted) return "Sessions can only be planned for accepted requests.";
            if (scheduledUtc < nowUtc + MinLeadTime) return "Choose a time in the future.";
            if (durationMinutes < MinDuration || durationMinutes > MaxDuration)
                return $"Duration must be between {MinDuration} and {MaxDuration} minutes.";
            return null;
        }

        // The other student confirms; the person who proposed the time cannot confirm it.
        public static bool CanConfirm(LearningSession session, string userId, ExchangeRequest request) =>
            session.Status == SessionStatus.Proposed &&
            IsParticipant(request, userId) &&
            session.ProposedById != userId;

        public static bool CanCancel(LearningSession session, string userId, ExchangeRequest request) =>
            IsParticipant(request, userId) &&
            (session.Status == SessionStatus.Proposed || session.Status == SessionStatus.Scheduled);

        // A confirmed (Scheduled) session can be marked finished by either participant at any time.
        public static bool CanComplete(LearningSession session, string userId, ExchangeRequest request, DateTime nowUtc) =>
            session.Status == SessionStatus.Scheduled &&
            IsParticipant(request, userId);

        // The in-app call room is open from 15 minutes before the start until the planned end plus one hour.
        public static readonly TimeSpan CallOpensBefore = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan CallStaysOpenAfter = TimeSpan.FromHours(1);

        public static bool CanJoinCall(LearningSession session, string userId, ExchangeRequest request, DateTime nowUtc) =>
            session.Status == SessionStatus.Scheduled &&
            IsParticipant(request, userId) &&
            nowUtc >= session.ScheduledAt - CallOpensBefore &&
            nowUtc <= session.ScheduledAt.AddMinutes(session.DurationMinutes) + CallStaysOpenAfter;

        // One rating per participant per completed session, never about yourself.
        public static string? ValidateRating(LearningSession session, ExchangeRequest request,
            string raterId, int stars, bool alreadyRated)
        {
            if (session.Status != SessionStatus.Completed) return "You can rate a session after it is completed.";
            if (!IsParticipant(request, raterId)) return "Only the students of this session can rate it.";
            if (alreadyRated) return "You have already rated this session.";
            if (stars < 1 || stars > 5) return "Choose between 1 and 5 stars.";
            return null;
        }

        public static double Average(IEnumerable<int> stars)
        {
            var list = stars.ToList();
            return list.Count == 0 ? 0 : Math.Round(list.Average(), 1);
        }
    }
}
