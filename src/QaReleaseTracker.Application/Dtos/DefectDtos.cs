using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Application.Dtos;

public sealed record DefectAttachmentDto(
    int Id,
    string FileName,
    string ContentType,
    string Kind,
    long SizeBytes);

public sealed record DefectDto(
    int Id,
    int ReleaseId,
    string Title,
    DefectSeverity Severity,
    DefectStatus Status,
    bool IsBlocker,
    string? ExternalKey,
    string? Description,
    string? StepsToReproduce,
    string? ExpectedResult,
    string? ActualResult,
    IReadOnlyList<DefectAttachmentDto> Attachments);

public sealed record CreateDefectRequest(
    int ReleaseId,
    string Title,
    DefectSeverity Severity,
    DefectStatus Status,
    bool IsBlocker,
    string? ExternalKey,
    string? Description = null,
    string? StepsToReproduce = null,
    string? ExpectedResult = null,
    string? ActualResult = null);

public sealed record UpdateDefectRequest(
    string Title,
    DefectSeverity Severity,
    DefectStatus Status,
    bool IsBlocker,
    string? ExternalKey,
    string? Description,
    string? StepsToReproduce,
    string? ExpectedResult,
    string? ActualResult);
