using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Application.Services;

public class DefectService
{
    public const int MaxAttachmentsPerDefect = 10;

    private readonly IQaRepository _repository;

    public DefectService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<DefectDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var defect = await _repository.GetDefectAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Defect {id} was not found.");

        return DefectMapper.ToDto(defect);
    }

    public async Task<DefectDto> CreateAsync(CreateDefectRequest request, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Title, request.Description, request.StepsToReproduce, request.ExpectedResult, request.ActualResult, request.ExternalKey);
        ValidateEnums(request.Severity, request.Status);

        var release = await _repository.GetReleaseAsync(request.ReleaseId, cancellationToken)
            ?? throw new NotFoundException($"Release {request.ReleaseId} was not found.");

        EnsureEditable(release);
        release.MarkInTestingAfterChange();

        var defect = new Defect
        {
            ReleaseId = release.Id,
            Title = request.Title.Trim(),
            Description = Normalize(request.Description),
            StepsToReproduce = Normalize(request.StepsToReproduce),
            ExpectedResult = Normalize(request.ExpectedResult),
            ActualResult = Normalize(request.ActualResult),
            Severity = request.Severity,
            Status = request.Status,
            IsBlocker = request.IsBlocker,
            ExternalKey = Normalize(request.ExternalKey)
        };

        _repository.AddDefect(defect);
        await _repository.SaveChangesAsync(cancellationToken);

        return DefectMapper.ToDto(defect);
    }

    public async Task<DefectDto> UpdateAsync(int id, UpdateDefectRequest request, CancellationToken cancellationToken = default)
    {
        ValidateText(request.Title, request.Description, request.StepsToReproduce, request.ExpectedResult, request.ActualResult, request.ExternalKey);
        ValidateEnums(request.Severity, request.Status);

        var defect = await _repository.GetDefectAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Defect {id} was not found.");

        var release = defect.Release ?? throw new NotFoundException($"Release {defect.ReleaseId} was not found.");
        EnsureEditable(release);
        release.MarkInTestingAfterChange();

        defect.Title = request.Title.Trim();
        defect.Description = Normalize(request.Description);
        defect.StepsToReproduce = Normalize(request.StepsToReproduce);
        defect.ExpectedResult = Normalize(request.ExpectedResult);
        defect.ActualResult = Normalize(request.ActualResult);
        defect.Severity = request.Severity;
        defect.Status = request.Status;
        defect.IsBlocker = request.IsBlocker;
        defect.ExternalKey = Normalize(request.ExternalKey);

        await _repository.SaveChangesAsync(cancellationToken);
        return DefectMapper.ToDto(defect);
    }

    public async Task<DefectAttachmentDto> AddAttachmentAsync(
        int defectId,
        string fileName,
        string storedName,
        string contentType,
        string kind,
        long sizeBytes,
        CancellationToken cancellationToken = default)
    {
        var defect = await _repository.GetDefectAsync(defectId, cancellationToken)
            ?? throw new NotFoundException($"Defect {defectId} was not found.");

        EnsureEditable(defect.Release ?? throw new NotFoundException($"Release {defect.ReleaseId} was not found."));

        if (defect.Attachments.Count >= MaxAttachmentsPerDefect)
        {
            throw new ValidationException($"A defect can have at most {MaxAttachmentsPerDefect} attachments.");
        }

        if (kind == "video" && defect.Attachments.Any(a => a.Kind == "video"))
        {
            throw new ValidationException("A defect can have only one video.");
        }

        var attachment = new DefectAttachment
        {
            DefectId = defect.Id,
            FileName = fileName,
            StoredName = storedName,
            ContentType = contentType,
            Kind = kind,
            SizeBytes = sizeBytes,
            CreatedAt = DateTime.UtcNow
        };

        _repository.AddAttachment(attachment);
        await _repository.SaveChangesAsync(cancellationToken);

        return new DefectAttachmentDto(attachment.Id, attachment.FileName, attachment.ContentType, attachment.Kind, attachment.SizeBytes);
    }

    public async Task<DefectAttachment> GetAttachmentEntityAsync(int id, CancellationToken cancellationToken = default) =>
        await _repository.GetAttachmentAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Attachment {id} was not found.");

    public async Task<string> RemoveAttachmentAsync(int id, CancellationToken cancellationToken = default)
    {
        var attachment = await GetAttachmentEntityAsync(id, cancellationToken);
        var release = attachment.Defect?.Release
            ?? throw new NotFoundException($"Release for attachment {id} was not found.");

        EnsureEditable(release);

        var storedName = attachment.StoredName;
        _repository.RemoveAttachment(attachment);
        await _repository.SaveChangesAsync(cancellationToken);
        return storedName;
    }

    private static void EnsureEditable(Release release)
    {
        if (release.Status is ReleaseStatus.Approved or ReleaseStatus.Released)
        {
            throw new DomainException("Defects cannot be changed on an approved or released version.");
        }
    }

    private static void ValidateEnums(DefectSeverity severity, DefectStatus status)
    {
        if (!Enum.IsDefined(severity))
        {
            throw new ValidationException("Defect severity is invalid.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new ValidationException("Defect status is invalid.");
        }
    }

    private static void ValidateText(
        string title,
        string? description,
        string? steps,
        string? expected,
        string? actual,
        string? externalKey)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("Defect title is required.");
        }

        if (title.Trim().Length > 250)
        {
            throw new ValidationException("Defect title cannot exceed 250 characters.");
        }

        if (!string.IsNullOrWhiteSpace(externalKey) && externalKey.Trim().Length > 80)
        {
            throw new ValidationException("External key cannot exceed 80 characters.");
        }

        EnsureMaxLength(description, 4000, "Description");
        EnsureMaxLength(steps, 4000, "Steps to reproduce");
        EnsureMaxLength(expected, 2000, "Expected result");
        EnsureMaxLength(actual, 2000, "Actual result");
    }

    private static void EnsureMaxLength(string? value, int max, string field)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > max)
        {
            throw new ValidationException($"{field} cannot exceed {max} characters.");
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
