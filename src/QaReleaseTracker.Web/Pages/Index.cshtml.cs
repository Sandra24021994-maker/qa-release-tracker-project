using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;

namespace QaReleaseTracker.Web.Pages;

public class IndexModel : PageModel
{
    private readonly ReleaseService _releases;
    private readonly ReleaseEvaluationService _evaluation;

    public IndexModel(ReleaseService releases, ReleaseEvaluationService evaluation)
    {
        _releases = releases;
        _evaluation = evaluation;
    }

    public IReadOnlyList<ReleaseListItemDto> Releases { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Releases = await _releases.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostEvaluateAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _evaluation.EvaluateAsync(id, cancellationToken);
            return RedirectToPage("/Releases/Details", new { id });
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Releases = await _releases.ListAsync(cancellationToken);
            return Page();
        }
    }
}
