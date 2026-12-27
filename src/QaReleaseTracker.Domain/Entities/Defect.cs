using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Entities;

public class Defect
{
    public int Id { get; set; }
    public int ReleaseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? StepsToReproduce { get; set; }
    public string? ExpectedResult { get; set; }
    public string? ActualResult { get; set; }
    public DefectSeverity Severity { get; set; }
    public DefectStatus Status { get; set; } = DefectStatus.Open;
    public bool IsBlocker { get; set; }
    public string? ExternalKey { get; set; }

    public Release? Release { get; set; }
    public ICollection<DefectAttachment> Attachments { get; set; } = new List<DefectAttachment>();

    public bool IsOpen() =>
        Status is DefectStatus.Open or DefectStatus.InProgress;
}
