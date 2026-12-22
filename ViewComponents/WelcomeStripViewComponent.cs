using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.ViewComponents
{
    public class WelcomeStripViewComponent : ViewComponent
    {
        private readonly ISkillRepository _skills;

        public WelcomeStripViewComponent(ISkillRepository skills)
        {
            _skills = skills;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var mine = await _skills.GetSkillsByStudent(userId);
            var name = UserClaimsPrincipal.FindFirstValue("FullName") ?? User.Identity?.Name ?? "Student";

            return View((
                Name: name,
                Teaching: mine.Count(s => s.ListingType == SkillOptions.Teach),
                Learning: mine.Count(s => s.ListingType == SkillOptions.Learn)));
        }
    }
}
