using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public interface IUserDataCleaner
    {
        Task RemoveUserDataAsync(string userId);
    }

    // Removes everything that belongs to a student, in an order that respects the foreign keys
    // (ratings, then sessions, then requests), so the account itself can be deleted afterwards.
    public class UserDataCleaner : IUserDataCleaner
    {
        private readonly ISkillRepository _skills;
        private readonly IRepository<ExchangeRequest> _requests;
        private readonly IRepository<LearningSession> _sessions;
        private readonly IRepository<Notification> _notifications;
        private readonly IRepository<LearningPlanItem> _plan;
        private readonly IRepository<AvailabilitySlot> _slots;
        private readonly IRepository<SessionRating> _ratingRows;
        private readonly IRatingService _ratings;
        private readonly IAdminStatsService _stats;

        public UserDataCleaner(ISkillRepository skills, IRepository<ExchangeRequest> requests,
            IRepository<LearningSession> sessions, IRepository<Notification> notifications,
            IRepository<LearningPlanItem> plan, IRepository<AvailabilitySlot> slots,
            IRepository<SessionRating> ratingRows, IRatingService ratings, IAdminStatsService stats)
        {
            _skills = skills; _requests = requests; _sessions = sessions; _notifications = notifications;
            _plan = plan; _slots = slots; _ratingRows = ratingRows; _ratings = ratings; _stats = stats;
        }

        public async Task RemoveUserDataAsync(string userId)
        {
            var myRequests = (await _requests.FindAsync(new { SenderId = userId }))
                .Concat(await _requests.FindAsync(new { ReceiverId = userId }))
                .DistinctBy(r => r.RequestId).ToList();

            foreach (var request in myRequests)
            {
                foreach (var session in await _sessions.FindAsync(new { RequestId = request.RequestId }))
                {
                    foreach (var rating in await _ratingRows.FindAsync(new { SessionId = session.SessionId }))
                        await _ratings.DeleteAsync(rating.RatingId); // also clears the cached average
                    await _sessions.DeleteAsync(session.SessionId);
                }
                await _requests.DeleteAsync(request.RequestId);
            }

            foreach (var skill in await _skills.GetSkillsByStudent(userId))
                await _skills.DeleteSkill(skill.SkillId);

            foreach (var item in await _notifications.FindAsync(new { UserId = userId }))
                await _notifications.DeleteAsync(item.NotificationId);
            foreach (var item in await _plan.FindAsync(new { UserId = userId }))
                await _plan.DeleteAsync(item.LearningPlanItemId);
            foreach (var item in await _slots.FindAsync(new { UserId = userId }))
                await _slots.DeleteAsync(item.AvailabilitySlotId);

            _stats.Invalidate();
        }
    }
}
