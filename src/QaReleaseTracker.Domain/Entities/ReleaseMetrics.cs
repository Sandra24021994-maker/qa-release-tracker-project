namespace QaReleaseTracker.Domain.Entities;

/// <summary>
/// Keyless projection of the SQL view v_release_metrics.
/// </summary>
public class ReleaseMetrics
{
    public int ReleaseId { get; set; }
    public int ProjectId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string TargetEnv { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TotalTests { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
    public decimal PassRate { get; set; }
    public int OpenBlockers { get; set; }
    public int OpenDefects { get; set; }
    public int FlakySuites { get; set; }
    public int TestRunCount { get; set; }
}
