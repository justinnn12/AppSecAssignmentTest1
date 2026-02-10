//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.RazorPages;

//namespace AppSecAssignmentTest1.Pages
//{
//    public class LogoutModel : PageModel
//    {

//        private readonly SignInManager<IdentityUser> signInManager;
//        public LogoutModel(SignInManager<IdentityUser> signInManager)
//        {
//            this.signInManager = signInManager;
//        }

//        public void OnGet()
//        {
//        }

//        public async Task<IActionResult> OnPostLogoutAsync()
//        {
//            HttpContext.Session.Clear();
//            await signInManager.SignOutAsync();
//            return RedirectToPage("Login");
//        }
//        public async Task<IActionResult> OnPostDontLogoutAsync()
//        {
//            return RedirectToPage("Index");
//        }
//    }
//}

using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AppSecAssignmentTest1.Pages
{
    public class LogoutModel : PageModel
    {
        private readonly SignInManager<IdentityUser> signInManager;
        private readonly UserManager<IdentityUser> userManager;
        private readonly AuditLogService _auditLogService;

        public LogoutModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            AuditLogService auditLogService)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            _auditLogService = auditLogService;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            // Get user email before clearing session
            var userEmail = HttpContext.Session.GetString("UserEmail");

            // Clear session data
            HttpContext.Session.Clear();

            // Sign out from Identity
            await signInManager.SignOutAsync();

            // Log logout activity
            if (!string.IsNullOrEmpty(userEmail))
            {
                await _auditLogService.LogLogoutAsync(userEmail);

                // Optional: Remove session claim from user
                var user = await userManager.FindByEmailAsync(userEmail);
                if (user != null)
                {
                    var claims = await userManager.GetClaimsAsync(user);
                    var sessionClaim = claims.FirstOrDefault(c => c.Type == "SessionId");
                    if (sessionClaim != null)
                    {
                        await userManager.RemoveClaimAsync(user, sessionClaim);
                    }
                }
            }

            // Redirect to login page
            return RedirectToPage("Login");
        }

        public async Task<IActionResult> OnPostDontLogoutAsync()
        {
            return RedirectToPage("Index");
        }
    }
}