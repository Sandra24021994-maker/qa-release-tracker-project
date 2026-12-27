using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Web.Storage;

namespace QaReleaseTracker.Web.Pages.Defects;

[RequestSizeLimit(32 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 32 * 1024 * 1024)]
public class EditModel : PageModel
{
    private readonly DefectService _defects;
    private readonly ReleaseService _releases;
    private readonly DefectAttachmentUploader _uploads;

    public EditModel(DefectService defects, ReleaseService releases, DefectAttachmentUploader uploads)
    {
        _defects = defects;
        _releases = releases;
        _uploads = uploads;
    }

    public DefectDto? Defect { get; private set; }
    public ReleaseDetailsDto? Release { get; private set; }
    public string? Message { get; private set; }
    public bool IsError { get; private set; }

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
    public DefectStatus? Status { get; set; }

    [BindProperty]
    public bool IsBlocker { get; set; }

    [BindProperty]
    public string? ExternalKey { get; set; }

    [BindProperty]
    public List<IFormFile>? Images { get; set; }

    [BindProperty]
    public IFormFile? Video { get; set; }

    public bool CanEdit => Release is not null && Release.Status is not ReleaseStatus.Approved and not ReleaseStatus.Released;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        BindFromDefect();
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
            if (string.IsNullOrWhiteSpace(Title) || Severity is null || Status is null)
            {
                throw new InvalidOperationException("Title, severity, and status are required.");
            }

            await _defects.UpdateAsync(
                id,
                new UpdateDefectRequest(Title, Severity.Value, Status.Value, IsBlocker, ExternalKey, Description, StepsToReproduce, ExpectedResult, ActualResult),
                cancellationToken);
            await _uploads.SaveAsync(id, Images, Video, cancellationToken);
            return RedirectToPage("/Releases/Details", new { id = Defect!.ReleaseId });
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
            await LoadAsync(id, cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAttachmentAsync(int id, int attachmentId, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return Page();
        }

        try
        {
            await _uploads.DeleteAsync(attachmentId, cancellationToken);
            Message = "Attachment removed.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
            IsError = true;
        }

        await LoadAsync(id, cancellationToken);
        BindFromDefect();
        return Page();
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            Defect = await _defects.GetAsync(id, cancellationToken);
            Release = await _releases.GetAsync(Defect.ReleaseId, cancellationToken);
            return true;
        }
        catch (NotFoundException)
        {
            Defect = null;
            Release = null;
            Response.StatusCode = StatusCodes.Status404NotFound;
            return false;
        }
    }

    private void BindFromDefect()
    {
        if (Defect is null)
        {
            return;
        }

        Title = Defect.Title;
        Description = Defect.Description;
        StepsToReproduce = Defect.StepsToReproduce;
        ExpectedResult = Defect.ExpectedResult;
        ActualResult = Defect.ActualResult;
        Severity = Defect.Severity;
        Status = Defect.Status;
        IsBlocker = Defect.IsBlocker;
        ExternalKey = Defect.ExternalKey;
    }
}
