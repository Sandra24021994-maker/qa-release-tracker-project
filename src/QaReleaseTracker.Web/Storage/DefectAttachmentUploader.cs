using QaReleaseTracker.Application.Services;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Web.Storage;

public class DefectAttachmentUploader
{
    private readonly DefectService _defects;
    private readonly DefectFileStore _files;

    public DefectAttachmentUploader(DefectService defects, DefectFileStore files)
    {
        _defects = defects;
        _files = files;
    }

    public async Task SaveAsync(
        int defectId,
        IEnumerable<IFormFile>? images,
        IFormFile? video,
        CancellationToken cancellationToken = default)
    {
        var imageFiles = (images ?? []).Where(file => file.Length > 0).ToList();
        if (video is { Length: > 0 })
        {
            await SaveOneAsync(defectId, video, "video", cancellationToken);
        }

        foreach (var image in imageFiles)
        {
            await SaveOneAsync(defectId, image, "image", cancellationToken);
        }
    }

    public async Task DeleteAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        var storedName = await _defects.RemoveAttachmentAsync(attachmentId, cancellationToken);
        _files.Delete(storedName);
    }

    private async Task SaveOneAsync(int defectId, IFormFile file, string kind, CancellationToken cancellationToken)
    {
        var stored = await _files.SaveAsync(file, kind, cancellationToken);
        try
        {
            await _defects.AddAttachmentAsync(
                defectId,
                stored.FileName,
                stored.StoredName,
                stored.ContentType,
                stored.Kind,
                stored.SizeBytes,
                cancellationToken);
        }
        catch
        {
            _files.Delete(stored.StoredName);
            throw;
        }
    }
}
