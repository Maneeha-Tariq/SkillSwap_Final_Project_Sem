using Microsoft.AspNetCore.Identity;

namespace SkillSwap_Second_delieverable.Data
{
    public class ApplicationUser:IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }

        public string? Bio { get; set; }

        public string? University { get; set; }

        public string? Department { get; set; }

        public int? Semester { get; set; }
    }
}
