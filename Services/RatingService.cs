using Microsoft.Extensions.Caching.Memory;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public record RatingSummary(double Average, int Count);

    public interface IRatingService
    {
        Task<RatingSummary> GetSummaryAsync(string userId);
        Task<List<SessionRating>> GetForUserAsync(string userId);
        Task<bool> HasRatedAsync(int sessionId, string raterId);
        Task AddAsync(SessionRating rating);
        Task DeleteAsync(int ratingId);
        Task<List<SessionRating>> GetAllAsync();
    }

    // Average ratings are shown on profiles, so they are cached and cleared whenever a rating changes.
    public class RatingService : IRatingService
    {
        private readonly IRepository<SessionRating> _ratings;
        private readonly IMemoryCache _cache;

        public RatingService(IRepository<SessionRating> ratings, IMemoryCache cache)
        {
            _ratings = ratings;
            _cache = cache;
        }

        private static string Key(string userId) => "rating:" + userId;

        public async Task<RatingSummary> GetSummaryAsync(string userId)
        {
            var summary = await _cache.GetOrCreateAsync(Key(userId), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                var list = await GetForUserAsync(userId);
                return new RatingSummary(SessionRules.Average(list.Select(r => r.Stars)), list.Count);
            });
            return summary!;
        }

        public async Task<List<SessionRating>> GetForUserAsync(string userId) =>
            (await _ratings.FindAsync(new { RateeId = userId }))
                .OrderByDescending(r => r.CreatedAt).ToList();

        public async Task<bool> HasRatedAsync(int sessionId, string raterId) =>
            (await _ratings.FindAsync(new { SessionId = sessionId, RaterId = raterId })).Any();

        public async Task AddAsync(SessionRating rating)
        {
            rating.CreatedAt = rating.CreatedAt == default ? DateTime.UtcNow : rating.CreatedAt;
            rating.RatingId = await _ratings.AddAsync(rating);
            _cache.Remove(Key(rating.RateeId));
        }

        public async Task DeleteAsync(int ratingId)
        {
            var rating = await _ratings.GetByIdAsync(ratingId);
            if (rating == null) return;
            await _ratings.DeleteAsync(ratingId);
            _cache.Remove(Key(rating.RateeId));
        }

        public async Task<List<SessionRating>> GetAllAsync() =>
            (await _ratings.GetAllAsync()).OrderByDescending(r => r.CreatedAt).ToList();
    }
}
