using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    public class StudentsController : Controller
    {
        private readonly IStudentDirectory _students;
        private readonly ISkillRepository _skills;
        private readonly ILearningPlanService _learningPlan;
        private readonly IAvailabilityService _availability;
        private readonly IRatingService _ratings;

        public StudentsController(IStudentDirectory students, ISkillRepository skills,
            ILearningPlanService learningPlan, IAvailabilityService availability, IRatingService ratings)
        {
            _ratings = ratings;
            _availability = availability;
            _learningPlan = learningPlan;
            _students = students;
            _skills = skills;
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var student = string.IsNullOrEmpty(id) ? null : await _students.FindAsync(id);
            if (student == null) return NotFound();

            var skills = await _skills.GetSkillsByStudent(student.Id);
            var directory = await _students.GetAllAsync();
            var reviews = (await _ratings.GetForUserAsync(student.Id)).Take(10)
                .Select(r => new ReviewItem(directory.GetValueOrDefault(r.RaterId)?.FullName ?? "Student",
                    r.Stars, r.Comment, r.CreatedAt))
                .ToList();

            return View(new StudentProfileViewModel
            {
                Student = student,
                Availability = await _availability.GetAsync(student.Id),
                PlanIds = await _learningPlan.GetAsync(User),
                Teaches = skills.Where(s => s.ListingType == SkillOptions.Teach).ToList(),
                WantsToLearn = skills.Where(s => s.ListingType == SkillOptions.Learn).ToList(),
                Rating = await _ratings.GetSummaryAsync(student.Id),
                Reviews = reviews,
                IsSelf = student.Id == User.FindFirstValue(ClaimTypes.NameIdentifier)
            });
        }
    }
}
