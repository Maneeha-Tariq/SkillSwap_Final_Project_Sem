using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ISkillRepository _skills;
        private readonly IStudentDirectory _students;
        private readonly IAvailabilityService _availability;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ISkillRepository skills,
            IStudentDirectory students,
            IAvailabilityService availability)
        {
            _availability = availability;
            _userManager = userManager;
            _signInManager = signInManager;
            _skills = skills;
            _students = students;
        }

        public IActionResult Index() => View();

        public IActionResult Privacy() => View();

        // Shown when a signed-in user opens a page their role does not allow (for example /Admin).
        public IActionResult AccessDenied() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            return View(await BuildProfileAsync(user, new ProfileFormModel
            {
                FullName = user.FullName,
                University = user.University,
                Department = user.Department,
                Semester = user.Semester,
                Bio = user.Bio,
                Availability = await _availability.GetAsync(user.Id)
            }));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Form")] ProfileFormModel form)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
                return View(nameof(Profile), await BuildProfileAsync(user, form));

            user.FullName = form.FullName.Trim();
            user.University = form.University?.Trim();
            user.Department = form.Department?.Trim();
            user.Semester = form.Semester;
            user.Bio = form.Bio?.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Profile update failed: " +
                    string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            var oldClaims = (await _userManager.GetClaimsAsync(user)).Where(c => c.Type == "FullName").ToList();
            if (oldClaims.Count > 0)
                await _userManager.RemoveClaimsAsync(user, oldClaims);
            await _userManager.AddClaimAsync(user, new Claim("FullName", user.FullName));

            await _availability.SaveAsync(user.Id, form.Availability);
            await _signInManager.RefreshSignInAsync(user);
            _students.Invalidate();

            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction(nameof(Profile));
        }

        private async Task<ProfileViewModel> BuildProfileAsync(ApplicationUser user, ProfileFormModel form)
        {
            var mine = await _skills.GetSkillsByStudent(user.Id);

            return new ProfileViewModel
            {
                Form = form,
                Email = user.Email ?? "",
                Username = user.UserName ?? "",
                TeachCount = mine.Count(s => s.ListingType == SkillOptions.Teach),
                LearnCount = mine.Count(s => s.ListingType == SkillOptions.Learn)
            };
        }
    }
}
