using Microsoft.AspNetCore.Mvc.RazorPages;

namespace QaReleaseTracker.Web.Pages;

public class ErrorModel : PageModel
{
    public string Message { get; private set; } = "An error occurred.";

    public void OnGet(string? message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            Message = message;
        }
    }
}
