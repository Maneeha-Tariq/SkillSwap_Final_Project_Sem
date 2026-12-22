using Microsoft.Extensions.Configuration;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Repository;

namespace SkillSwap.Tests
{
    // These tests check the parts of Repository<T> that run before any SQL is sent,
    // so they need no database: entity mapping and filter validation.
    public class RepositoryTests
    {
        private static IConfiguration Config(bool withConnection = true) =>
            new ConfigurationBuilder().AddInMemoryCollection(withConnection
                ? new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = "Server=none;Database=none" }
                : new Dictionary<string, string?>()).Build();

        [Fact]
        public void EveryEntityUsedByTheApp_HasATableMapping()
        {
            // The constructor throws NotSupportedException for an entity without a mapping.
            new Repository<Skill>(Config());
            new Repository<Notification>(Config());
            new Repository<ExchangeRequest>(Config());
            new Repository<LearningPlanItem>(Config());
            new Repository<AvailabilitySlot>(Config());
            new Repository<LearningSession>(Config());
            new Repository<SessionRating>(Config());
        }

        [Fact]
        public void UnmappedEntity_IsRejected() =>
            Assert.Throws<NotSupportedException>(() => new Repository<ErrorViewModel>(Config()));

        [Fact]
        public void MissingConnectionString_IsReported() =>
            Assert.Throws<InvalidOperationException>(() => new Repository<Skill>(Config(withConnection: false)));

        [Fact]
        public async Task Find_WithUnknownProperty_IsRejectedBeforeAnySqlRuns()
        {
            // Column names come from entity properties only, so a typo or injected text cannot reach the SQL.
            var repo = new Repository<Skill>(Config());

            await Assert.ThrowsAsync<ArgumentException>(() => repo.FindAsync(new { Title = "x", Nope = 1 }));
        }

        [Fact]
        public async Task Find_WithEmptyFilter_IsRejected()
        {
            var repo = new Repository<Skill>(Config());

            await Assert.ThrowsAsync<ArgumentException>(() => repo.FindAsync(new { }));
        }
    }
}
