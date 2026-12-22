namespace SkillSwap_Second_delieverable.Models
{
    // One saved skill in a student's learning plan (dbo.LearningPlanItems).
    public class LearningPlanItem
    {
        public int LearningPlanItemId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int SkillId { get; set; }
    }
}
