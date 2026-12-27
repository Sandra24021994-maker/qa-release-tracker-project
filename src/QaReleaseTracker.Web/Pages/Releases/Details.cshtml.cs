using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Web.Storage;

namespace QaReleaseTracker.Web.Pages.Releases;

[RequestSizeLimit(32 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 32 * 1024 * 1024)]
public class DetailsModel : PageModel
{
    private readonly ReleaseService _releases;
    private readonly ReleaseEvaluationService _evaluation;
    private readonly ReadinessService _readiness;
    private readonly TestRunService _testRuns;
    private readonly DefectService _defects;
    private readonly DefectAttachmentUploader _uploads;

    public DetailsModel(
        ReleaseService releases,
        ReleaseEvaluationService evaluation,
        ReadinessService readiness,
        TestRunService testRuns,
        DefectService defects,
        DefectAttachmentUploader uploads)
    {
        _releases = releases;
        _evaluation = evaluation;
        _readiness = readiness;
        _testRuns = testRuns;
        _defects = defects;
        _uploads = uploads;
    }

    public ReleaseDetailsDto? Release { get; private set; }
    public ReadinessReportDto? Readiness { get; private set; }
    public string? Message { get; private set; }
    public bool IsError { get; private set; }
    public bool CanEdit => Release is not null && Release.Status is not ReleaseStatus.Approved and not ReleaseStatus.Released;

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

    [BindProperty]
    public string Title { get; set; } = string.Empty;

    [BindProperty]
    public string? Description { get; set; }

    [BindProperty]
    public string? StepsToReproduce { get; set; }

    [BindProperty]
    public string? ExpectedResult { get; set; }

    [BindProperty]
    public string? ActualResult { get; set; }

    [BindProperty]
    public DefectSeverity? Severity { get; set; }

    [BindProperty]
    public bool IsBlocker { get; set; }

    [BindProperty]
    public string? ExternalKey { get; set; }

    [BindProperty]
    public List<IFormFile>? Images { get; set; }

    [BindProperty]
    public IFormFile? Video { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        await LoadAsync(id, cancellationToken);
        if (Release is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostEvaluateAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _evaluation.EvaluateAsync(id, cancellationToken);
            Message = $"Evaluation completed. Status: {result.Status}, score: {result.Score}.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
        }

        await LoadAsync(id, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _releases.ApproveAsync(id, cancellationToken);
            Message = "Release approved.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
        }

        await LoadAsync(id, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAddTestRunAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(SuiteName) || TotalTests is null || Passed is null || Failed is null || Skipped is null)
            {
                throw new InvalidOperationException("Suite, total, passed, failed, and skipped are required.");
            }

            await _testRuns.IngestAsync(
                new CreateTestRunRequest(id, SuiteName, TotalTests.Value, Passed.Value, Failed.Value, Skipped.Value, ParseDuration(), DateTime.UtcNow),
                cancellationToken);
            Message = "Test run saved.";
            ClearTestRunForm();
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
        }

        await LoadAsync(id, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAddDefectAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Title) || Severity is null)
            {
                throw new InvalidOperationException("Title and severity are required.");
            }

            var created = await _defects.CreateAsync(
                new CreateDefectRequest(id, Title, Severity.Value, DefectStatus.Open, IsBlocker, ExternalKey, Description, StepsToReproduce, ExpectedResult, ActualResult),
                cancellationToken);

            try
            {
                await _uploads.SaveAsync(created.Id, Images, Video, cancellationToken);
                Message = "Defect saved.";
            }
            catch (Exception uploadEx)
            {
                Message = $"Defect saved, but evidence could not be attached: {uploadEx.Message}";
                IsError = true;
            }

            ClearDefectForm();
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
        }

        await LoadAsync(id, cancellationToken);
        return Page();
    }

    private async Task LoadAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            Release = await _releases.GetAsync(id, cancellationToken);
            Readiness = await _readiness.GetAsync(id, cancellationToken);
        }
        catch (NotFoundException)
        {
            Release = null;
            Readiness = null;
        }
    }

    private int ParseDuration()
    {
        var raw = Request.Form["durationMs"].ToString();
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

    private void ClearTestRunForm()
    {
        SuiteName = string.Empty;
        TotalTests = null;
        Passed = null;
        Failed = null;
        Skipped = null;
        DurationMs = null;
    }

    private void ClearDefectForm()
    {
        Title = string.Empty;
        Description = null;
        StepsToReproduce = null;
        ExpectedResult = null;
        ActualResult = null;
        Severity = null;
        IsBlocker = false;
        ExternalKey = null;
        Images = null;
        Video = null;
    }
}
