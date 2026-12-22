using System.Security.Claims;
using System.Text.Json;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public interface ILearningPlanService
    {
        Task<List<int>> GetAsync(ClaimsPrincipal user);
        Task AddAsync(ClaimsPrincipal user, int skillId);
        Task RemoveAsync(ClaimsPrincipal user, int skillId);
    }

    // The database keeps the learning plan permanently (it survives logout and restarts).
    // ASP.NET Core Session holds a temporary copy so pages do not query it every time.
    public class LearningPlanService : ILearningPlanService
    {
        private readonly IRepository<LearningPlanItem> _items;
        private readonly IHttpContextAccessor _accessor;

        public LearningPlanService(IRepository<LearningPlanItem> items, IHttpContextAccessor accessor)
        {
            _items = items;
            _accessor = accessor;
        }

        private ISession Session => _accessor.HttpContext!.Session;

        private static string UserId(ClaimsPrincipal user) =>
            user.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // The user ID in the key keeps accounts sharing a browser separate.
        private static string Key(ClaimsPrincipal user) => "LearningPlan:" + UserId(user);

        public async Task<List<int>> GetAsync(ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true) return new List<int>();

            await Session.LoadAsync();
            var json = Session.GetString(Key(user));
            if (json != null)
                return JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();

            // First visit in this session (for example just after login): read the saved plan.
            var ids = (await _items.FindAsync(new { UserId = UserId(user) }))
                .Select(i => i.SkillId)
                .Distinct()
                .ToList();
            Session.SetString(Key(user), JsonSerializer.Serialize(ids));
            return ids;
        }

        public async Task AddAsync(ClaimsPrincipal user, int skillId)
        {
            var existing = await _items.FindAsync(new { UserId = UserId(user), SkillId = skillId });
            if (!existing.Any())
                await _items.AddAsync(new LearningPlanItem { UserId = UserId(user), SkillId = skillId });

            Session.Remove(Key(user)); // reload from the database on the next read
        }

        public async Task RemoveAsync(ClaimsPrincipal user, int skillId)
        {
            foreach (var item in await _items.FindAsync(new { UserId = UserId(user), SkillId = skillId }))
                await _items.DeleteAsync(item.LearningPlanItemId);

            Session.Remove(Key(user));
        }
    }
}
