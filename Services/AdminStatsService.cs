using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public record AdminStats(
        int Users, int Admins, int Skills, int TeachListings, int LearnListings,
        int Requests, int PendingRequests, int AcceptedRequests,
        int Sessions, int CompletedSessions, int Ratings, double AverageRating, DateTime GeneratedAt);

    public interface IAdminStatsService
    {
        Task<AdminStats> GetAsync();
        void Invalidate();
    }

    // The dashboard counts rows in several tables, so the result is cached for a minute.
    public class AdminStatsService : IAdminStatsService
    {
        private const string CacheKey = "admin:stats";
        private readonly UserManager<ApplicationUser> _users;
        private readonly ISkillRepository _skills;
        private readonly IRepository<ExchangeRequest> _requests;
        private readonly IRepository<LearningSession> _sessions;
        private readonly IRatingService _ratings;
        private readonly IMemoryCache _cache;

        public AdminStatsService(UserManager<ApplicationUser> users, ISkillRepository skills,
            IRepository<ExchangeRequest> requests, IRepository<LearningSession> sessions,
            IRatingService ratings, IMemoryCache cache)
        {
            _users = users; _skills = skills; _requests = requests;
            _sessions = sessions; _ratings = ratings; _cache = cache;
        }

        public async Task<AdminStats> GetAsync()
        {
            var stats = await _cache.GetOrCreateAsync(CacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
                var skills = await _skills.GetAllSkills();
                var requests = (await _requests.GetAllAsync()).ToList();
                var sessions = (await _sessions.GetAllAsync()).ToList();
                var ratings = await _ratings.GetAllAsync();

                return new AdminStats(
                    _users.Users.Count(),
                    (await _users.GetUsersInRoleAsync(AppRoles.Admin)).Count,
                    skills.Count,
                    skills.Count(s => s.ListingType == SkillOptions.Teach),
                    skills.Count(s => s.ListingType == SkillOptions.Learn),
                    requests.Count,
                    requests.Count(r => r.Status == RequestStatus.Pending),
                    requests.Count(r => r.Status == RequestStatus.Accepted),
                    sessions.Count,
                    sessions.Count(s => s.Status == SessionStatus.Completed),
                    ratings.Count,
                    SessionRules.Average(ratings.Select(r => r.Stars)),
                    DateTime.UtcNow);
            });
            return stats!;
        }

        public void Invalidate() => _cache.Remove(CacheKey);
    }
}
