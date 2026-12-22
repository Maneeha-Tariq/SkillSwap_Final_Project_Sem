using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Repository;
using Xunit;

namespace SkillSwap.Tests
{
    // Single-entity CRUD tests for SkillRepository. The SQL calls of the base repository are replaced
    // by an in-memory list, so these tests run without a database and still check the repository's own
    // behaviour: assigned ids, lookups, updates, deletes and cache invalidation.
    public class SkillRepositoryCrudTests
    {
        private class InMemorySkillRepository : SkillRepository
        {
            private int _nextId = 1;
            public List<Skill> Rows { get; } = new();
            public int DatabaseReads { get; private set; }

            public InMemorySkillRepository() : base(
                new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                    { ["ConnectionStrings:DefaultConnection"] = "Server=none;Database=none" }).Build(),
                new MemoryCache(new MemoryCacheOptions())) { }

            public override Task<IEnumerable<Skill>> GetAllAsync() { DatabaseReads++; return Task.FromResult<IEnumerable<Skill>>(Rows.ToList()); }
            public override Task<Skill?> GetByIdAsync(int id) => Task.FromResult(Rows.FirstOrDefault(r => r.SkillId == id));
            public override Task<int> AddAsync(Skill skill) { var id = _nextId++; Rows.Add(new Skill { SkillId = id, Title = skill.Title, Description = skill.Description, Category = skill.Category, StudentId = skill.StudentId, Level = skill.Level, ListingType = skill.ListingType }); return Task.FromResult(id); }
            public override Task UpdateAsync(Skill skill) { Rows[Rows.FindIndex(r => r.SkillId == skill.SkillId)] = skill; return Task.CompletedTask; }
            public override Task DeleteAsync(int id) { Rows.RemoveAll(r => r.SkillId == id); return Task.CompletedTask; }
        }

        private static Skill NewSkill(string title = "Python", string student = "ali") => new()
        {
            Title = title, Description = "desc", Category = "Programming", StudentId = student, Level = "Beginner", ListingType = "Teach"
        };

        [Fact]
        public async Task Create_AssignsIdAndCanBeReadBack()
        {
            var repo = new InMemorySkillRepository();
            var skill = NewSkill();

            await repo.AddSkill(skill);

            Assert.True(skill.SkillId > 0);
            Assert.Equal("Python", (await repo.GetSkillById(skill.SkillId))!.Title);
        }

        [Fact]
        public async Task Read_ByStudent_ReturnsOnlyThatStudentsSkills()
        {
            var repo = new InMemorySkillRepository();
            await repo.AddSkill(NewSkill("Python", "ali"));
            await repo.AddSkill(NewSkill("Design", "sara"));

            var mine = await repo.GetSkillsByStudent("ali");

            Assert.Equal("Python", Assert.Single(mine).Title);
        }

        [Fact]
        public async Task Update_ChangesTheStoredSkill()
        {
            var repo = new InMemorySkillRepository();
            var skill = NewSkill();
            await repo.AddSkill(skill);

            skill.Title = "Advanced Python";
            await repo.UpdateSkill(skill);

            Assert.Equal("Advanced Python", (await repo.GetSkillById(skill.SkillId))!.Title);
        }

        [Fact]
        public async Task Delete_RemovesTheSkill()
        {
            var repo = new InMemorySkillRepository();
            var skill = NewSkill();
            await repo.AddSkill(skill);

            await repo.DeleteSkill(skill.SkillId);

            Assert.Null(await repo.GetSkillById(skill.SkillId));
            Assert.Empty(await repo.GetAllSkills());
        }

        [Fact]
        public async Task GetAllSkills_IsCached_UntilAWriteHappens()
        {
            var repo = new InMemorySkillRepository();
            await repo.AddSkill(NewSkill("Python"));

            await repo.GetAllSkills();
            await repo.GetAllSkills();
            Assert.Equal(1, repo.DatabaseReads); // second call came from the cache

            await repo.AddSkill(NewSkill("Design"));
            var all = await repo.GetAllSkills();

            Assert.Equal(2, repo.DatabaseReads); // the write cleared the cache
            Assert.Equal(2, all.Count);
        }
    }
}
