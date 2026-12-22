using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Services
{
    public interface IAvailabilityService
    {
        Task<List<string>> GetAsync(string userId);
        Task<IReadOnlyDictionary<string, List<string>>> GetAllAsync();
        Task SaveAsync(string userId, IEnumerable<string> slots);
    }

    public class AvailabilityService : IAvailabilityService
    {
        private readonly IRepository<AvailabilitySlot> _slots;

        public AvailabilityService(IRepository<AvailabilitySlot> slots)
        {
            _slots = slots;
        }

        public async Task<List<string>> GetAsync(string userId) =>
            InOrder((await _slots.FindAsync(new { UserId = userId })).Select(s => s.Slot));

        public async Task<IReadOnlyDictionary<string, List<string>>> GetAllAsync() =>
            (await _slots.GetAllAsync())
                .GroupBy(s => s.UserId)
                .ToDictionary(g => g.Key, g => InOrder(g.Select(s => s.Slot)));

        // Adds and removes only what changed. Unknown values are ignored.
        public async Task SaveAsync(string userId, IEnumerable<string> slots)
        {
            var wanted = InOrder(slots).ToHashSet();
            var existing = (await _slots.FindAsync(new { UserId = userId })).ToList();

            foreach (var old in existing.Where(e => !wanted.Contains(e.Slot)))
                await _slots.DeleteAsync(old.AvailabilitySlotId);

            foreach (var slot in wanted.Where(w => existing.All(e => e.Slot != w)))
                await _slots.AddAsync(new AvailabilitySlot { UserId = userId, Slot = slot });
        }

        private static List<string> InOrder(IEnumerable<string> slots) =>
            SkillOptions.TimeSlots.Intersect(slots).ToList();
    }
}
