using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Web.Pages;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly AuthService _auth;

    public RegisterModel(AuthService auth)
    {
        _auth = auth;
    }

    [BindProperty]
    public string DisplayName { get; set; } = string.Empty;

    [BindProperty]
    public string Username { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    [BindProperty]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? Error { get; private set; }
    public IReadOnlyDictionary<string, string> FieldErrors { get; private set; } = new Dictionary<string, string>();

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(DisplayName))
        {
            errors["DisplayName"] = "This field is required.";
        }

        if (string.IsNullOrWhiteSpace(Username))
        {
            errors["Username"] = "This field is required.";
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            errors["Password"] = "This field is required.";
        }

        if (string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            errors["ConfirmPassword"] = "This field is required.";
        }

        if (errors.Count > 0)
        {
            FieldErrors = errors;
            return Page();
        }

        try
        {
            var user = await _auth.RegisterAsync(Username, DisplayName, Password, ConfirmPassword, cancellationToken);
            await SignInAsync(user);
            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            return Page();
        }
    }

    private async Task SignInAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new("username", user.Username)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}
