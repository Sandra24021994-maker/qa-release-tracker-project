namespace QaReleaseTracker.Domain.Entities;

public class DefectAttachment
{
    public int Id { get; set; }
    public int DefectId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Defect? Defect { get; set; }
}
