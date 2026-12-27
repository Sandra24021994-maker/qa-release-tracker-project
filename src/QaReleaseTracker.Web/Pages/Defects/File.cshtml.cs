using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Web.Storage;

namespace QaReleaseTracker.Web.Pages.Defects;

public class FileModel : PageModel
{
    private readonly DefectService _defects;
    private readonly DefectFileStore _files;

    public FileModel(DefectService defects, DefectFileStore files)
    {
        _defects = defects;
        _files = files;
    }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var attachment = await _defects.GetAttachmentEntityAsync(id, cancellationToken);
            var path = _files.GetPath(attachment.StoredName);
            return new PhysicalFileResult(path, attachment.ContentType)
            {
                EnableRangeProcessing = true
            };
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
