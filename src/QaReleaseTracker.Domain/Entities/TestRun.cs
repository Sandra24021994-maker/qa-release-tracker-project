namespace QaReleaseTracker.Domain.Entities;

public class TestRun
{
    public int Id { get; set; }
    public int ReleaseId { get; set; }
    public string SuiteName { get; set; } = string.Empty;
    public int TotalTests { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
    public int DurationMs { get; set; }
    public DateTime ExecutedAt { get; set; }

    public Release? Release { get; set; }

    public decimal PassRate =>
        TotalTests == 0 ? 0 : Math.Round(Passed * 100m / TotalTests, 2);
}
