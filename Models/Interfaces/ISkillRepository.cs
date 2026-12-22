namespace SkillSwap_Second_delieverable.Models.Interfaces
{
    public interface ISkillRepository
    {
        Task<IReadOnlyList<Skill>> GetAllSkills();
        Task<Skill?> GetSkillById(int id);
        Task<IReadOnlyList<Skill>> GetSkillsByStudent(string studentId);
        Task AddSkill(Skill skill);
        Task UpdateSkill(Skill skill);
        Task DeleteSkill(int id);
    }
}
