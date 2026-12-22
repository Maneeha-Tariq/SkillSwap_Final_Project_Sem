using Microsoft.Extensions.Caching.Memory;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap.Tests
{
    public class RatingServiceTests
    {
        private readonly FakeRepository<SessionRating> _repo = new("RatingId");
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());
        private RatingService Create() => new(_repo, _cache);

        private static SessionRating Rating(int session, string rater, string ratee, int stars) =>
            new() { SessionId = session, RaterId = rater, RateeId = ratee, Stars = stars };

        [Fact]
        public async Task Summary_AveragesOnlyRatingsAboutThatUser()
        {
            var service = Create();
            await service.AddAsync(Rating(1, "a", "sara", 5));
            await service.AddAsync(Rating(2, "b", "sara", 4));
            await service.AddAsync(Rating(3, "sara", "a", 1));

            var summary = await service.GetSummaryAsync("sara");

            Assert.Equal(4.5, summary.Average);
            Assert.Equal(2, summary.Count);
        }

        [Fact]
        public async Task Summary_NoRatings_IsZero()
        {
            var summary = await Create().GetSummaryAsync("nobody");

            Assert.Equal(0, summary.Count);
            Assert.Equal(0, summary.Average);
        }

        [Fact]
        public async Task Summary_IsCached_ButClearedWhenARatingIsAdded()
        {
            var service = Create();
            await service.AddAsync(Rating(1, "a", "sara", 2));
            Assert.Equal(2, (await service.GetSummaryAsync("sara")).Average);

            _repo.Rows.Add(new SessionRating { RatingId = 99, RateeId = "sara", Stars = 5 }); // behind the service's back
            Assert.Equal(1, (await service.GetSummaryAsync("sara")).Count);                    // still the cached value

            await service.AddAsync(Rating(2, "b", "sara", 5));                                 // a write clears the cache
            Assert.Equal(3, (await service.GetSummaryAsync("sara")).Count);
        }

        [Fact]
        public async Task Delete_RemovesTheRating_AndClearsTheCache()
        {
            var service = Create();
            await service.AddAsync(Rating(1, "a", "sara", 5));
            await service.AddAsync(Rating(2, "b", "sara", 1));
            var id = (await service.GetForUserAsync("sara")).First(r => r.Stars == 1).RatingId;
            Assert.Equal(3, (await service.GetSummaryAsync("sara")).Average);

            await service.DeleteAsync(id);

            Assert.Equal(5, (await service.GetSummaryAsync("sara")).Average);
        }

        [Fact]
        public async Task Delete_UnknownId_DoesNothing()
        {
            var service = Create();
            await service.AddAsync(Rating(1, "a", "sara", 5));

            await service.DeleteAsync(12345);

            Assert.Single(await service.GetForUserAsync("sara"));
        }

        [Fact]
        public async Task HasRated_IsPerSessionAndPerRater()
        {
            var service = Create();
            await service.AddAsync(Rating(7, "a", "sara", 5));

            Assert.True(await service.HasRatedAsync(7, "a"));
            Assert.False(await service.HasRatedAsync(7, "sara"));
            Assert.False(await service.HasRatedAsync(8, "a"));
        }

        [Fact]
        public async Task Add_SetsCreatedAt()
        {
            var rating = Rating(1, "a", "sara", 5);
            await Create().AddAsync(rating);

            Assert.NotEqual(default, rating.CreatedAt);
            Assert.True(rating.RatingId > 0);
        }
    }
}
