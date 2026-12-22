using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Controllers
{
    [Authorize]
    public class MatchesController : Controller
    {
        private readonly IMatchingService _matching;

        public MatchesController(IMatchingService matching)
        {
            _matching = matching;
        }

        [HttpGet]
        public async Task<IActionResult> Index() =>
            View(await _matching.FindMatchesAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
    }
}
