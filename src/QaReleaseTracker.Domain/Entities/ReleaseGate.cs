namespace QaReleaseTracker.Domain.Entities;

public class ReleaseGate
{
    public int Id { get; set; }
    public int ReleaseId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public DateTime EvaluatedAt { get; set; }

    public Release? Release { get; set; }
}
