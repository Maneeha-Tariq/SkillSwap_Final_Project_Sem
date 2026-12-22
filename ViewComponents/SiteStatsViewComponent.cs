using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.ViewComponents
{
    // Real numbers for the home page, computed from the cached lists.
    public class SiteStatsViewComponent : ViewComponent
    {
        private readonly ISkillRepository _skills;
        private readonly IStudentDirectory _students;

        public SiteStatsViewComponent(ISkillRepository skills, IStudentDirectory students)
        {
            _skills = skills;
            _students = students;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var skills = await _skills.GetAllSkills();
            var students = await _students.GetAllAsync();

            return View(new SiteStats(
                students.Count,
                skills.Count(s => s.ListingType == SkillOptions.Teach),
                SkillOptions.Categories.Length));
        }
    }
}
