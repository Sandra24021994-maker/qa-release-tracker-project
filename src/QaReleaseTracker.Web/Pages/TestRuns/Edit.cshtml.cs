using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Web.Pages.TestRuns;

public class EditModel : PageModel
{
    private readonly TestRunService _testRuns;
    private readonly ReleaseService _releases;

    public EditModel(TestRunService testRuns, ReleaseService releases)
    {
        _testRuns = testRuns;
        _releases = releases;
    }

    public TestRunDto? TestRun { get; private set; }
    public ReleaseDetailsDto? Release { get; private set; }
    public string? Error { get; private set; }

    [BindProperty]
    public string SuiteName { get; set; } = string.Empty;

    [BindProperty]
    public int? TotalTests { get; set; }

    [BindProperty]
    public int? Passed { get; set; }

    [BindProperty]
    public int? Failed { get; set; }

    [BindProperty]
    public int? Skipped { get; set; }

    [BindProperty]
    public int? DurationMs { get; set; }

    public bool CanEdit => Release is not null && Release.Status is not ReleaseStatus.Approved and not ReleaseStatus.Released;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        SuiteName = TestRun!.SuiteName;
        TotalTests = TestRun.TotalTests;
        Passed = TestRun.Passed;
        Failed = TestRun.Failed;
        Skipped = TestRun.Skipped;
        DurationMs = TestRun.DurationMs;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        try
        {
            if (string.IsNullOrWhiteSpace(SuiteName) || TotalTests is null || Passed is null || Failed is null || Skipped is null)
            {
                throw new InvalidOperationException("Suite, total, passed, failed, and skipped are required.");
            }

            await _testRuns.UpdateAsync(
                id,
                new UpdateTestRunRequest(SuiteName, TotalTests.Value, Passed.Value, Failed.Value, Skipped.Value, ParseDuration()),
                cancellationToken);
            return RedirectToPage("/Releases/Details", new { id = TestRun!.ReleaseId });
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
            TestRun = await _testRuns.GetAsync(id, cancellationToken);
            Release = await _releases.GetAsync(TestRun.ReleaseId, cancellationToken);
            return true;
        }
        catch (NotFoundException)
        {
            TestRun = null;
            Release = null;
            Response.StatusCode = StatusCodes.Status404NotFound;
            return false;
        }
    }

    private int ParseDuration()
    {
        var raw = Request.Form["DurationMs"].ToString();
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = Request.Form["durationMs"].ToString();
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return 0;
        }

        if (!int.TryParse(raw, out var duration) || duration < 0)
        {
            throw new InvalidOperationException("Duration must be a whole number 0 or greater.");
        }

        return duration;
    }
}
