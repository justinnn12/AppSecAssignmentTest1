using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AppSecAssignmentTest1.Pages
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ErrorModel : PageModel
    {
        public int StatusCode { get; private set; }
        public string Title { get; private set; }
        public string Message { get; private set; }
        public string RequestId { get; private set; }

        public void OnGet(int? id)
        {
            // id is the status code when re-executed from UseStatusCodePagesWithReExecute("/Error/{0}")
            StatusCode = id ?? HttpContext.Response.StatusCode;

            RequestId = HttpContext.TraceIdentifier;

            // Map friendly messages
            switch (StatusCode)
            {
                case 400:
                    Title = "Bad request";
                    Message = "The server could not understand the request.";
                    break;
                case 401:
                    Title = "Unauthorized";
                    Message = "You need to login to access that resource.";
                    break;
                case 403:
                    Title = "Forbidden";
                    Message = "You do not have permission to access this resource.";
                    break;
                case 404:
                    Title = "Page not found";
                    Message = "The page you requested could not be found.";
                    break;
                case 500:
                    Title = "Server error";
                    Message = "An unexpected error occurred on the server.";
                    break;
                default:
                    Title = $"Error {StatusCode}";
                    Message = "An error occurred while processing your request.";
                    break;
            }
        }
    }
}