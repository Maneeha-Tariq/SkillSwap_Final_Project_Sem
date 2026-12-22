using System.ComponentModel.DataAnnotations;

namespace SkillSwap_Second_delieverable.Models.ViewModels
{
    public class ProfileFormModel
    {
        [Required, StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(150)]
        public string? University { get; set; }

        [StringLength(100)]
        public string? Department { get; set; }

        [Range(1, 12)]
        public int? Semester { get; set; }

        [StringLength(500)]
        [Display(Name = "Short Introduction")]
        public string? Bio { get; set; }

        public List<string> Availability { get; set; } = new();
    }
}
