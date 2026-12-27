using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Web.Pages.Releases;

public class EditModel : PageModel
{
    private readonly ReleaseService _releases;

    public EditModel(ReleaseService releases)
    {
        _releases = releases;
    }

    public ReleaseDetailsDto? Release { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyDictionary<string, string> FieldErrors { get; private set; } = new Dictionary<string, string>();

    [BindProperty]
    public string Version { get; set; } = string.Empty;

    [BindProperty]
    public TargetEnvironment? TargetEnv { get; set; }

    [BindProperty]
    public DateOnly? ReleaseDate { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        Version = Release!.Version;
        TargetEnv = Release.TargetEnv;
        ReleaseDate = Release.ReleaseDate;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(Version))
        {
            errors["Version"] = "This field is required.";
        }

        if (TargetEnv is null)
        {
            errors["TargetEnv"] = "This field is required.";
        }

        if (errors.Count > 0)
        {
            FieldErrors = errors;
            return Page();
        }

        try
        {
            await _releases.UpdateAsync(id, new UpdateReleaseRequest(Version, TargetEnv!.Value, ReleaseDate), cancellationToken);
            return RedirectToPage("/Releases/Details", new { id });
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            return Page();
        }
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            Release = await _releases.GetAsync(id, cancellationToken);
            return true;
        }
        catch (NotFoundException)
        {
            Release = null;
            Response.StatusCode = StatusCodes.Status404NotFound;
            return false;
        }
    }
}
