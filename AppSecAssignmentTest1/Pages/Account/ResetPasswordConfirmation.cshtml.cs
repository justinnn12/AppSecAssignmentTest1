using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace AppSecAssignmentTest1.Pages.Account
{
    public class ResetPasswordConfirmationModel : PageModel
    {
        // Optional message (can be set via TempData from other pages)
        [TempData]
        public string Message { get; set; } = string.Empty;

        public void OnGet()
        {
            if (string.IsNullOrWhiteSpace(Message))
            {
                Message = "Your password has been updated. You can now log in with the new password.";
            }
        }
    }
}