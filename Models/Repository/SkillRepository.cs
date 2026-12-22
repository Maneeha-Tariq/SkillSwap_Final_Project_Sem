using Microsoft.Extensions.Caching.Memory;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Models.Repository
{
    // Reuses the generic CRUD and adds in-memory caching for the skill catalogue.
    // Every write removes the cached list so users never see old data after a change.
    public class SkillRepository : Repository<Skill>, ISkillRepository
    {
        private const string AllSkillsKey = "skills:all";
        private readonly IMemoryCache _cache;

        public SkillRepository(IConfiguration configuration, IMemoryCache cache) : base(configuration)
        {
            _cache = cache;
        }

        public async Task<IReadOnlyList<Skill>> GetAllSkills()
        {
            var skills = await _cache.GetOrCreateAsync(AllSkillsKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return (IReadOnlyList<Skill>)(await GetAllAsync())
                    .OrderByDescending(s => s.SkillId)
                    .ToList();
            });

            return skills!;
        }

        // Read straight from the database because callers may modify the returned object.
        public Task<Skill?> GetSkillById(int id) => GetByIdAsync(id);

        public async Task<IReadOnlyList<Skill>> GetSkillsByStudent(string studentId) =>
            (await GetAllSkills()).Where(s => s.StudentId == studentId).ToList();

        public async Task AddSkill(Skill skill)
        {
            skill.SkillId = await AddAsync(skill);
            _cache.Remove(AllSkillsKey);
        }

        public async Task UpdateSkill(Skill skill)
        {
            await UpdateAsync(skill);
            _cache.Remove(AllSkillsKey);
        }

        public async Task DeleteSkill(int id)
        {
            await DeleteAsync(id);
            _cache.Remove(AllSkillsKey);
        }
    }
}
