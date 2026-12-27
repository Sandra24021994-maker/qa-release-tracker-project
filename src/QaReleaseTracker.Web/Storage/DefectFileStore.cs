using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Web.Storage;

public sealed record StoredDefectFile(string FileName, string StoredName, string ContentType, string Kind, long SizeBytes);

public class DefectFileStore
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const long MaxVideoBytes = 25 * 1024 * 1024;

    private static readonly Dictionary<string, (string Kind, string ContentType, long MaxBytes)> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ("image", "image/jpeg", MaxImageBytes),
        [".jpeg"] = ("image", "image/jpeg", MaxImageBytes),
        [".png"] = ("image", "image/png", MaxImageBytes),
        [".gif"] = ("image", "image/gif", MaxImageBytes),
        [".webp"] = ("image", "image/webp", MaxImageBytes),
        [".mp4"] = ("video", "video/mp4", MaxVideoBytes),
        [".webm"] = ("video", "video/webm", MaxVideoBytes)
    };

    private readonly string _root;

    public DefectFileStore(IWebHostEnvironment environment)
    {
        _root = Path.Combine(environment.ContentRootPath, "uploads");
        Directory.CreateDirectory(_root);
    }

    public async Task<StoredDefectFile> SaveAsync(IFormFile file, string expectedKind, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            throw new ValidationException("The uploaded file is empty.");
        }

        var originalName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(originalName);
        if (string.IsNullOrWhiteSpace(originalName) || !Allowed.TryGetValue(extension, out var rule))
        {
            throw new ValidationException("Only JPG, PNG, GIF, WEBP images and MP4 or WEBM videos are allowed.");
        }

        if (!string.Equals(rule.Kind, expectedKind, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException(expectedKind == "image"
                ? "This field accepts image files only."
                : "This field accepts video files only.");
        }

        if (file.Length > rule.MaxBytes)
        {
            throw new ValidationException(rule.Kind == "image"
                ? "Each image must be 5 MB or smaller."
                : "The video must be 25 MB or smaller.");
        }

        await using var input = file.OpenReadStream();
        var header = new byte[16];
        var read = await input.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (!MatchesSignature(extension, header.AsSpan(0, read)))
        {
            throw new ValidationException("The uploaded file content does not match its type.");
        }

        input.Position = 0;
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Path.Combine(_root, storedName);
        await using (var output = File.Create(path))
        {
            await input.CopyToAsync(output, cancellationToken);
        }

        return new StoredDefectFile(originalName, storedName, rule.ContentType, rule.Kind, file.Length);
    }

    public string GetPath(string storedName)
    {
        var safeName = Path.GetFileName(storedName);
        if (!string.Equals(safeName, storedName, StringComparison.Ordinal) || storedName.Contains("..", StringComparison.Ordinal))
        {
            throw new ValidationException("Invalid attachment path.");
        }

        var path = Path.Combine(_root, safeName);
        if (!File.Exists(path))
        {
            throw new NotFoundException("The attachment file was not found.");
        }

        return path;
    }

    public void Delete(string storedName)
    {
        var safeName = Path.GetFileName(storedName);
        var path = Path.Combine(_root, safeName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static bool MatchesSignature(string extension, ReadOnlySpan<byte> header)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".gif" => header.Length >= 6 && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38,
            ".webp" => header.Length >= 12
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            ".mp4" => header.Length >= 8 && header[4] == 0x66 && header[5] == 0x74 && header[6] == 0x79 && header[7] == 0x70,
            ".webm" => header.Length >= 4 && header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
            _ => false
        };
    }
}
