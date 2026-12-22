using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    public class SkillController : Controller
    {
        private readonly ISkillRepository _skillRepository;
        private readonly IStudentDirectory _students;
        private readonly ILearningPlanService _learningPlan;
        private readonly IAvailabilityService _availability;

        public SkillController(ISkillRepository skillRepository, IStudentDirectory students,
            ILearningPlanService learningPlan, IAvailabilityService availability)
        {
            _availability = availability;
            _learningPlan = learningPlan;
            _skillRepository = skillRepository;
            _students = students;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] SkillFilter filter)
        {
            var departments = (await _students.GetAllAsync()).Values
                .Select(s => s.Department)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => d!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order()
                .ToList();

            return View(new ExploreViewModel
            {
                Filter = filter,
                Skills = await FilterSkillsAsync(filter),
                Departments = departments
            });
        }

        // Used by AJAX so the list updates without reloading the page.
        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] SkillFilter filter) =>
            PartialView("_SkillList", await FilterSkillsAsync(filter));

        private async Task<List<SkillCard>> FilterSkillsAsync(SkillFilter filter)
        {
            var students = await _students.GetAllAsync();
            IEnumerable<Skill> skills = await _skillRepository.GetAllSkills();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim();
                skills = skills.Where(s =>
                    Matches(s.Title, term) || Matches(s.Category, term) || Matches(s.Description, term));
            }

            if (!string.IsNullOrEmpty(filter.Category))
                skills = skills.Where(s => s.Category == filter.Category);
            if (!string.IsNullOrEmpty(filter.Level))
                skills = skills.Where(s => s.Level == filter.Level);
            if (!string.IsNullOrEmpty(filter.ListingType))
                skills = skills.Where(s => s.ListingType == filter.ListingType);
            if (!string.IsNullOrEmpty(filter.Department))
                skills = skills.Where(s => students.TryGetValue(s.StudentId, out var owner) &&
                    string.Equals(owner.Department, filter.Department, StringComparison.OrdinalIgnoreCase));

            // Only listings whose owner is free in the chosen time slot.
            if (!string.IsNullOrEmpty(filter.Availability) && SkillOptions.TimeSlots.Contains(filter.Availability))
            {
                var slots = await _availability.GetAllAsync();
                skills = skills.Where(s => slots.TryGetValue(s.StudentId, out var owned) &&
                    owned.Contains(filter.Availability));
            }

            var plan = await _learningPlan.GetAsync(User);

            return skills
                .Select(s => new SkillCard
                {
                    Skill = s,
                    Student = students.GetValueOrDefault(s.StudentId),
                    IsOwner = s.StudentId == CurrentUserId,
                    InLearningPlan = plan.Contains(s.SkillId)
                })
                .ToList();
        }

        private static bool Matches(string? value, string term) =>
            value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var skill = await _skillRepository.GetSkillById(id);
            if (skill == null) return NotFound();

            return View(new SkillDetailsViewModel
            {
                Skill = skill,
                Student = await _students.FindAsync(skill.StudentId),
                IsOwner = skill.StudentId == CurrentUserId,
                InLearningPlan = (await _learningPlan.GetAsync(User)).Contains(id)
            });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MySkills()
        {
            ViewData["PlanIds"] = await _learningPlan.GetAsync(User);
            return View(await _skillRepository.GetSkillsByStudent(CurrentUserId!));
        }

        [Authorize]
        [HttpGet]
        public IActionResult Create(string? type) =>
            View(new SkillFormModel
            {
                ListingType = type == SkillOptions.Learn ? SkillOptions.Learn : SkillOptions.Teach
            });

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SkillFormModel form)
        {
            if (!ModelState.IsValid) return View(form);

            var skill = new Skill { StudentId = CurrentUserId! };
            Apply(form, skill);
            await _skillRepository.AddSkill(skill);

            TempData["Success"] = $"\"{skill.Title}\" was published.";
            return RedirectToAction(nameof(MySkills));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var skill = await GetOwnSkillAsync(id);
            if (skill == null) return NotFound();

            return View(new SkillFormModel
            {
                SkillId = skill.SkillId,
                Title = skill.Title,
                Description = skill.Description,
                Category = skill.Category,
                Level = skill.Level,
                ListingType = skill.ListingType
            });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SkillFormModel form)
        {
            var skill = await GetOwnSkillAsync(form.SkillId);
            if (skill == null) return NotFound();
            if (!ModelState.IsValid) return View(form);

            Apply(form, skill);
            await _skillRepository.UpdateSkill(skill);

            TempData["Success"] = "Skill updated.";
            return RedirectToAction(nameof(MySkills));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (await GetOwnSkillAsync(id) == null) return NotFound();

            await _skillRepository.DeleteSkill(id);
            TempData["Success"] = "Skill removed.";
            return RedirectToAction(nameof(MySkills));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> LearningPlan()
        {
            var planIds = await _learningPlan.GetAsync(User);
            var students = await _students.GetAllAsync();

            var selected = (await _skillRepository.GetAllSkills())
                .Where(s => planIds.Contains(s.SkillId))
                .Select(s => new SkillCard
                {
                    Skill = s,
                    Student = students.GetValueOrDefault(s.StudentId),
                    IsOwner = s.StudentId == CurrentUserId,
                    InLearningPlan = true
                })
                .ToList();

            return View(selected);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToLearningPlan(int skillId)
        {
            if (await _skillRepository.GetSkillById(skillId) == null) return NotFound();

            await _learningPlan.AddAsync(User, skillId);

            TempData["Success"] = "Skill saved to your learning plan.";
            return RedirectToAction(nameof(LearningPlan));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromLearningPlan(int skillId)
        {
            await _learningPlan.RemoveAsync(User, skillId);
            return RedirectToAction(nameof(LearningPlan));
        }

        private async Task<Skill?> GetOwnSkillAsync(int id)
        {
            var skill = await _skillRepository.GetSkillById(id);
            return skill != null && skill.StudentId == CurrentUserId ? skill : null;
        }

        private static void Apply(SkillFormModel form, Skill skill)
        {
            skill.Title = form.Title.Trim();
            skill.Description = form.Description.Trim();
            skill.Category = form.Category;
            skill.Level = form.Level;
            skill.ListingType = form.ListingType;
        }
    }
}
