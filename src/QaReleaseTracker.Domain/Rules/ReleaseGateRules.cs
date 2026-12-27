using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Rules;

/// <summary>
/// Release gate business rules. Each rule is a class so evaluation can use polymorphism.
/// </summary>
public static class ReleaseGateRules
{
    public const decimal MinimumPassRate = 95m;
    public const string HasTestRuns = "HasTestRuns";
    public const string PassRateThreshold = "PassRateThreshold";
    public const string NoOpenBlockers = "NoOpenBlockers";
    public const string NoOpenCriticalDefects = "NoOpenCriticalDefects";
    public const string NoFailedTestsOnLatestRuns = "NoFailedTestsOnLatestRuns";

    private static readonly IReleaseGateRule[] Rules =
    [
        new HasTestRunsRule(),
        new PassRateThresholdRule(),
        new NoOpenBlockersRule(),
        new NoOpenCriticalDefectsRule(),
        new NoFailedTestsOnLatestRunsRule()
    ];

    public static IReadOnlyList<GateEvaluation> Evaluate(Release release) =>
        Rules.Select(rule => rule.Evaluate(release)).ToList();

    public static decimal CalculateReadinessScore(Release release, ReleaseMetrics? metrics = null)
    {
        var latestRuns = LatestRunsBySuite(release.TestRuns);
        if (latestRuns.Count == 0)
        {
            return 0;
        }

        var total = latestRuns.Sum(r => r.TotalTests);
        var passed = latestRuns.Sum(r => r.Passed);
        var passRate = total == 0 ? 0 : passed * 100m / total;

        var openBlockers = metrics?.OpenBlockers
            ?? release.Defects.Count(d => d.IsBlocker && d.IsOpen());
        var openCritical = release.Defects.Count(d => d.IsOpen() && d.Severity == DefectSeverity.Critical);
        var openHigh = release.Defects.Count(d => d.IsOpen() && d.Severity == DefectSeverity.High);
        var flakySuites = metrics?.FlakySuites ?? CountFlakySuites(release.TestRuns);

        var score = passRate;
        score -= openBlockers * 25m;
        score -= openCritical * 15m;
        score -= openHigh * 5m;
        score -= flakySuites * 8m;

        return Math.Clamp(Math.Round(score, 2), 0, 100);
    }

    public static IReadOnlyList<string> BlockingReasons(IEnumerable<GateEvaluation> gates) =>
        gates.Where(g => !g.Passed).Select(g => g.Reason).ToList();

    public static int CountFlakySuites(IEnumerable<TestRun> testRuns) =>
        testRuns
            .GroupBy(r => r.SuiteName, StringComparer.OrdinalIgnoreCase)
            .Count(g => g.Count() > 1 && g.Min(x => x.Failed) == 0 && g.Max(x => x.Failed) > 0);

    private static List<TestRun> LatestRunsBySuite(IEnumerable<TestRun> testRuns) =>
        testRuns
            .GroupBy(r => r.SuiteName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(x => x.ExecutedAt).ThenByDescending(x => x.Id).First())
            .ToList();
}
