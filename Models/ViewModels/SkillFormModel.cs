using System.ComponentModel.DataAnnotations;

namespace SkillSwap_Second_delieverable.Models.ViewModels
{
    // Only these fields can be posted. The owner is always taken from the signed-in user.
    public class SkillFormModel : IValidatableObject
    {
        public int SkillId { get; set; }

        [Required, StringLength(100, MinimumLength = 2)]
        [Display(Name = "Skill Title")]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(1000, MinimumLength = 10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        public string Level { get; set; } = SkillOptions.Levels[0];

        [Required]
        [Display(Name = "Listing Type")]
        public string ListingType { get; set; } = SkillOptions.Teach;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!SkillOptions.Categories.Contains(Category))
                yield return new ValidationResult("Choose a category from the list.", new[] { nameof(Category) });
            if (!SkillOptions.Levels.Contains(Level))
                yield return new ValidationResult("Choose a level from the list.", new[] { nameof(Level) });
            if (!SkillOptions.ListingTypes.Contains(ListingType))
                yield return new ValidationResult("Choose Teach or Learn.", new[] { nameof(ListingType) });
        }
    }
}
