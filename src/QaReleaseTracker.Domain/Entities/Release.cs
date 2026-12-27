using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Domain.Entities;

public class Release
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Version { get; set; } = string.Empty;
    public TargetEnvironment TargetEnv { get; set; }
    public ReleaseStatus Status { get; set; } = ReleaseStatus.Draft;
    public DateOnly? ReleaseDate { get; set; }

    public Project? Project { get; set; }
    public ICollection<TestRun> TestRuns { get; set; } = new List<TestRun>();
    public ICollection<Defect> Defects { get; set; } = new List<Defect>();
    public ICollection<ReleaseGate> Gates { get; set; } = new List<ReleaseGate>();

    public bool HasOpenBlocker() =>
        Defects.Any(d => d.IsBlocker && d.IsOpen());

    public void ApplyEvaluation(bool allGatesPassed)
    {
        if (Status is ReleaseStatus.Approved or ReleaseStatus.Released)
        {
            throw new DomainException("An approved or released version cannot be evaluated again.");
        }

        Status = allGatesPassed ? ReleaseStatus.Ready : ReleaseStatus.Blocked;
    }

    public void MarkInTestingAfterChange()
    {
        if (Status is ReleaseStatus.Draft or ReleaseStatus.Ready or ReleaseStatus.Blocked)
        {
            Status = ReleaseStatus.InTesting;
        }
    }

    public void Approve()
    {
        if (HasOpenBlocker())
        {
            throw new DomainException("A release cannot be Approved while an open blocker defect exists.");
        }

        if (Status != ReleaseStatus.Ready)
        {
            throw new DomainException("Only a release with Ready status can be approved.");
        }

        Status = ReleaseStatus.Approved;
    }
}
