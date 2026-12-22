using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SkillSwap_Second_delieverable.Hubs;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap.Tests
{
    public class AvailabilityServiceTests
    {
        private readonly FakeRepository<AvailabilitySlot> _repo = new("AvailabilitySlotId");

        [Fact]
        public async Task Save_AddsNewSlots_RemovesOldOnes_IgnoresUnknownValues()
        {
            var service = new AvailabilityService(_repo);

            await service.SaveAsync("u1", new[] { "Weekend mornings", "Weekday evenings", "Midnight party" });
            Assert.Equal(new[] { "Weekday evenings", "Weekend mornings" }, await service.GetAsync("u1"));

            await service.SaveAsync("u1", new[] { "Weekend mornings" });
            Assert.Equal(new[] { "Weekend mornings" }, await service.GetAsync("u1"));
            Assert.Single(_repo.Rows);
        }

        [Fact]
        public async Task Save_DoesNotTouchOtherUsers()
        {
            var service = new AvailabilityService(_repo);
            await service.SaveAsync("u1", new[] { "Weekend mornings" });
            await service.SaveAsync("u2", new[] { "Weekday evenings" });

            await service.SaveAsync("u1", Array.Empty<string>());

            Assert.Empty(await service.GetAsync("u1"));
            Assert.Single(await service.GetAsync("u2"));
        }

        [Fact]
        public async Task GetAll_GroupsByUser()
        {
            var service = new AvailabilityService(_repo);
            await service.SaveAsync("u1", new[] { "Weekend mornings" });
            await service.SaveAsync("u2", new[] { "Weekday evenings", "Weekend evenings" });

            var all = await service.GetAllAsync();

            Assert.Equal(2, all.Count);
            Assert.Equal(2, all["u2"].Count);
        }
    }

    public class NotificationServiceTests
    {
        private readonly FakeRepository<Notification> _repo = new("NotificationId");
        private readonly FakeHubContext _hub = new();
        private NotificationService Create() => new(_repo, _hub, NullLogger<NotificationService>.Instance);

        [Fact]
        public async Task Notify_SavesUnreadNotification_AndPushesItToTheUsersGroup()
        {
            await Create().NotifyAsync("sara", "Hello", "/Requests");

            var saved = Assert.Single(_repo.Rows);
            Assert.False(saved.IsRead);
            Assert.Equal("sara", saved.UserId);

            var (group, method, _) = Assert.Single(_hub.Sent);
            Assert.Equal("sara", group);
            Assert.Equal("ReceiveNotification", method);
        }

        [Fact]
        public async Task Notify_TrimsVeryLongMessages()
        {
            await Create().NotifyAsync("sara", new string('x', 800), "/");

            Assert.Equal(500, _repo.Rows[0].Message.Length);
        }

        [Fact]
        public async Task Notify_StillSucceedsWhenThePushFails()
        {
            _hub.Throw = true;

            await Create().NotifyAsync("sara", "Hello", "/");

            Assert.Single(_repo.Rows); // saved even though the live push failed
        }

        [Fact]
        public async Task UnreadCount_CountsOnlyUnreadForThatUser()
        {
            var service = Create();
            await service.NotifyAsync("sara", "one", "/");
            await service.NotifyAsync("sara", "two", "/");
            await service.NotifyAsync("ali", "other", "/");
            _repo.Rows[0].IsRead = true;

            Assert.Equal(1, await service.GetUnreadCountAsync("sara"));
        }
    }

    public class LearningPlanServiceTests
    {
        private readonly FakeRepository<LearningPlanItem> _repo = new("LearningPlanItemId");
        private readonly FakeSession _session = new();

        private LearningPlanService Create() =>
            new(_repo, new HttpContextAccessor { HttpContext = new DefaultHttpContext { Session = _session } });

        private static ClaimsPrincipal User(string id) =>
            new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, id) }, "test"));

        [Fact]
        public async Task Add_SavesToDatabase_AndIgnoresDuplicates()
        {
            var service = Create();

            await service.AddAsync(User("u1"), 5);
            await service.AddAsync(User("u1"), 5);

            Assert.Single(_repo.Rows);
            Assert.Equal(new List<int> { 5 }, await service.GetAsync(User("u1")));
        }

        [Fact]
        public async Task Get_AfterNewLogin_ReloadsThePlanFromTheDatabase()
        {
            await Create().AddAsync(User("u1"), 5);
            _session.Clear(); // a new login starts with an empty session

            Assert.Equal(new List<int> { 5 }, await Create().GetAsync(User("u1")));
        }

        [Fact]
        public async Task Remove_DeletesFromDatabaseAndSession()
        {
            var service = Create();
            await service.AddAsync(User("u1"), 5);
            await service.GetAsync(User("u1"));

            await service.RemoveAsync(User("u1"), 5);

            Assert.Empty(_repo.Rows);
            Assert.Empty(await service.GetAsync(User("u1")));
        }

        [Fact]
        public async Task Plans_AreSeparatePerUser()
        {
            var service = Create();
            await service.AddAsync(User("u1"), 5);
            await service.AddAsync(User("u2"), 9);

            Assert.Equal(new List<int> { 5 }, await service.GetAsync(User("u1")));
            Assert.Equal(new List<int> { 9 }, await service.GetAsync(User("u2")));
        }

        [Fact]
        public async Task Get_AnonymousUser_ReturnsEmptyList() =>
            Assert.Empty(await Create().GetAsync(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}

namespace SkillSwap.Tests
{


    public class AdminServiceTests
    {
        [Theory]
        [InlineData("admin", "student", false, true)]
        [InlineData("admin", "admin", false, false)]   // not your own account
        [InlineData("admin", "other-admin", true, false)] // never another administrator
        public void CanDelete_ProtectsAdminsAndSelf(string me, string target, bool targetIsAdmin, bool expected) =>
            Assert.Equal(expected, AdminService.CanDelete(me, target, targetIsAdmin));
    }

    public class UserDataCleanerTests
    {
        [Fact]
        public async Task RemoveUserData_DeletesEverythingOfThatUser_AndNothingElse()
        {
            var skills = new FakeSkillRepository();
            var requests = new FakeRepository<ExchangeRequest>("RequestId");
            var sessions = new FakeRepository<LearningSession>("SessionId");
            var notes = new FakeRepository<Notification>("NotificationId");
            var plan = new FakeRepository<LearningPlanItem>("LearningPlanItemId");
            var slots = new FakeRepository<AvailabilitySlot>("AvailabilitySlotId");
            var ratingRows = new FakeRepository<SessionRating>("RatingId");
            var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
            var ratings = new RatingService(ratingRows, cache);

            skills.Skills.AddRange(new[] { TestData.NewSkill(1, "bob", "A", "Other"), TestData.NewSkill(2, "sam", "B", "Other") });
            await requests.AddAsync(new ExchangeRequest { SenderId = "bob", ReceiverId = "sam" });
            await requests.AddAsync(new ExchangeRequest { SenderId = "sam", ReceiverId = "zed" });
            await sessions.AddAsync(new LearningSession { RequestId = 1 });
            await sessions.AddAsync(new LearningSession { RequestId = 2 });
            await ratings.AddAsync(new SessionRating { SessionId = 1, RaterId = "sam", RateeId = "bob", Stars = 5 });
            await ratings.AddAsync(new SessionRating { SessionId = 2, RaterId = "zed", RateeId = "sam", Stars = 4 });
            await notes.AddAsync(new Notification { UserId = "bob" });
            await notes.AddAsync(new Notification { UserId = "sam" });
            await plan.AddAsync(new LearningPlanItem { UserId = "bob", SkillId = 2 });
            await slots.AddAsync(new AvailabilitySlot { UserId = "bob", Slot = "Weekend mornings" });
            Assert.Equal(5, (await ratings.GetSummaryAsync("bob")).Average); // fills the cache

            var stats = new NoStats();
            await new UserDataCleaner(skills, requests, sessions, notes, plan, slots, ratingRows, ratings, stats)
                .RemoveUserDataAsync("bob");

            Assert.Equal(new[] { 2 }, skills.Skills.Select(s => s.SkillId));
            Assert.Single(requests.Rows);
            Assert.Single(sessions.Rows);
            Assert.Single(ratingRows.Rows);
            Assert.Equal("sam", notes.Rows.Single().UserId);
            Assert.Empty(plan.Rows);
            Assert.Empty(slots.Rows);
            Assert.Equal(0, (await ratings.GetSummaryAsync("bob")).Count); // cached average was cleared
            Assert.True(stats.Cleared);
        }

        private class NoStats : IAdminStatsService
        {
            public bool Cleared;
            public Task<AdminStats> GetAsync() => throw new NotSupportedException();
            public void Invalidate() => Cleared = true;
        }
    }
}
