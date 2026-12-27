using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Web.Pages.Releases;

public class CreateModel : PageModel
{
    private readonly ProjectService _projects;
    private readonly ReleaseService _releases;

    public CreateModel(ProjectService projects, ReleaseService releases)
    {
        _projects = projects;
        _releases = releases;
    }

    public IReadOnlyList<ProjectDto> Projects { get; private set; } = [];
    public string? Error { get; private set; }
    public IReadOnlyDictionary<string, string> FieldErrors { get; private set; } = new Dictionary<string, string>();

    [BindProperty]
    public int ProjectId { get; set; }

    [BindProperty]
    public string Version { get; set; } = string.Empty;

    [BindProperty]
    public TargetEnvironment? TargetEnv { get; set; }

    [BindProperty]
    public DateOnly? ReleaseDate { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Projects = await _projects.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Projects = await _projects.ListAsync(cancellationToken);

        var errors = new Dictionary<string, string>();
        if (ProjectId <= 0)
        {
            errors["ProjectId"] = "This field is required.";
        }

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
            var created = await _releases.CreateAsync(
                new CreateReleaseRequest(ProjectId, Version, TargetEnv!.Value, ReleaseDate),
                cancellationToken);
            return RedirectToPage("/Releases/Details", new { id = created.Id });
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            return Page();
        }
    }
}
