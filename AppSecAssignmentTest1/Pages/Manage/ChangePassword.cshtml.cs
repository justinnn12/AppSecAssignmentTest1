using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AppSecAssignmentTest1.Pages.Manage
{
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly PasswordHistoryService _passwordHistoryService;

        public ChangePasswordModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            PasswordHistoryService passwordHistoryService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _passwordHistoryService = passwordHistoryService;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required]
            public string OldPassword { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 12)]
            public string NewPassword { get; set; }

            [Required]
            [Compare(nameof(NewPassword))]
            public string ConfirmNewPassword { get; set; }
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Login");

            // Check history
            var reused = await _passwordHistoryService.IsPasswordReusedAsync(user, Input.NewPassword, historyCount: 2);
            if (reused)
            {
                ModelState.AddModelError("", "You cannot reuse your last 2 passwords.");
                return Page();
            }

            var result = await _userManager.ChangePasswordAsync(user, Input.OldPassword, Input.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return Page();
            }

            // Record new password into history
            await _passwordHistoryService.AddPasswordToHistoryAsync(user);

            // Optional: reset access failed count
            await _userManager.ResetAccessFailedCountAsync(user);

            await _signInManager.RefreshSignInAsync(user);
            TempData["StatusMessage"] = "Your password has been changed.";

            return RedirectToPage("/Index");
        }
    }
}