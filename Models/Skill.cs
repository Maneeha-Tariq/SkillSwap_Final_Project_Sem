using System.ComponentModel.DataAnnotations;

namespace SkillSwap_Second_delieverable.Models
{
    // Database entity. Every property maps to a column in dbo.Skills.
    public class Skill
    {
        public int SkillId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Level { get; set; } = SkillOptions.Levels[0];

        public string ListingType { get; set; } = SkillOptions.Teach;

        public string StudentId { get; set; } = string.Empty;
    }
}
