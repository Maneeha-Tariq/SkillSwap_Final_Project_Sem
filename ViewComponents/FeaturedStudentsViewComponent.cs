using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.ViewComponents
{
    // The six students who most recently posted a teachable skill.
    public class FeaturedStudentsViewComponent : ViewComponent
    {
        private readonly ISkillRepository _skills;
        private readonly IStudentDirectory _students;

        public FeaturedStudentsViewComponent(ISkillRepository skills, IStudentDirectory students)
        {
            _skills = skills;
            _students = students;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var skills = await _skills.GetAllSkills();
            var students = await _students.GetAllAsync();

            var featured = skills
                .GroupBy(s => s.StudentId)
                .Where(g => students.ContainsKey(g.Key) && g.Any(s => s.ListingType == SkillOptions.Teach))
                .Take(6)
                .Select(g => new StudentProfileViewModel
                {
                    Student = students[g.Key],
                    Teaches = g.Where(s => s.ListingType == SkillOptions.Teach).Take(3).ToList(),
                    WantsToLearn = g.Where(s => s.ListingType == SkillOptions.Learn).Take(3).ToList()
                })
                .ToList();

            return View(featured);
        }
    }
}
