using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.ViewComponents
{
    // Badge showing how many listings the signed-in student has posted.
    public class SkillCountViewComponent : ViewComponent
    {
        private readonly ISkillRepository _repository;

        public SkillCountViewComponent(ISkillRepository repository)
        {
            _repository = repository;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return View(0);

            return View((await _repository.GetSkillsByStudent(userId)).Count);
        }
    }
}
