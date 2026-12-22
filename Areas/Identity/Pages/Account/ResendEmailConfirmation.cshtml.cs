#nullable disable
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SkillSwap_Second_delieverable.Data;

namespace SkillSwap_Second_delieverable.Areas.Identity.Pages.Account
{
    public class ResendEmailConfirmationModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public ResendEmailConfirmationModel(UserManager<ApplicationUser> userManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required, EmailAddress]
            public string Email { get; set; }
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user != null && !await _userManager.IsEmailConfirmedAsync(user))
            {
                var userId = await _userManager.GetUserIdAsync(user);
                var token = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(await _userManager.GenerateEmailConfirmationTokenAsync(user)));
                var link = Url.Page("/Account/ConfirmEmail", pageHandler: null,
                    values: new { area = "Identity", userId, code = token }, protocol: Request.Scheme);

                await _emailSender.SendEmailAsync(Input.Email, "Confirm your SkillSwap email",
                    $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(link!)}'>clicking here</a>.");
            }

            // The same answer is shown for unknown or already confirmed emails so accounts cannot be probed.
            TempData["Success"] = "If that account needs confirmation, a new link has been sent.";
            return RedirectToPage("./Login");
        }
    }
}
