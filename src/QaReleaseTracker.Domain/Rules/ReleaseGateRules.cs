using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Rules;

/// <summary>
/// Release gate business rules. Thresholds are explicit so they are easy to defend.
/// </summary>
public static class ReleaseGateRules
{
    public const decimal MinimumPassRate = 95m;
    public const string HasTestRuns = "HasTestRuns";
    public const string PassRateThreshold = "PassRateThreshold";
    public const string NoOpenBlockers = "NoOpenBlockers";
    public const string NoOpenCriticalDefects = "NoOpenCriticalDefects";
    public const string NoFailedTestsOnLatestRuns = "NoFailedTestsOnLatestRuns";

    public static IReadOnlyList<GateEvaluation> Evaluate(Release release)
    {
        var testRuns = release.TestRuns.ToList();
        var defects = release.Defects.ToList();
        var latestRuns = LatestRunsBySuite(testRuns);

        return
        [
            EvaluateHasTestRuns(testRuns),
            EvaluatePassRate(latestRuns),
            EvaluateNoOpenBlockers(defects),
            EvaluateNoOpenCritical(defects),
            EvaluateNoFailedTests(latestRuns)
        ];
    }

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

    private static GateEvaluation EvaluateHasTestRuns(IReadOnlyCollection<TestRun> testRuns) =>
        testRuns.Count > 0
            ? new GateEvaluation(HasTestRuns, GateResult.Passed, "At least one test run exists.")
            : new GateEvaluation(HasTestRuns, GateResult.Failed, "This release has no test runs.");

    private static GateEvaluation EvaluatePassRate(IReadOnlyCollection<TestRun> latestRuns)
    {
        if (latestRuns.Count == 0)
        {
            return new GateEvaluation(PassRateThreshold, GateResult.Failed, "Pass rate cannot be calculated because there are no tests.");
        }

        var total = latestRuns.Sum(r => r.TotalTests);
        var passed = latestRuns.Sum(r => r.Passed);
        var passRate = total == 0 ? 0 : Math.Round(passed * 100m / total, 2);

        return passRate >= MinimumPassRate
            ? new GateEvaluation(PassRateThreshold, GateResult.Passed, $"Pass rate {passRate}% is above the {MinimumPassRate}% threshold.")
            : new GateEvaluation(PassRateThreshold, GateResult.Failed, $"Pass rate {passRate}% is below the {MinimumPassRate}% threshold.");
    }

    private static GateEvaluation EvaluateNoOpenBlockers(IReadOnlyCollection<Defect> defects)
    {
        var openBlockers = defects.Where(d => d.IsBlocker && d.IsOpen()).ToList();
        return openBlockers.Count == 0
            ? new GateEvaluation(NoOpenBlockers, GateResult.Passed, "There are no open blocker defects.")
            : new GateEvaluation(NoOpenBlockers, GateResult.Failed, $"Open blocker defects: {string.Join(", ", openBlockers.Select(d => d.Title))}.");
    }

    private static GateEvaluation EvaluateNoOpenCritical(IReadOnlyCollection<Defect> defects)
    {
        var openCritical = defects.Where(d => d.IsOpen() && d.Severity == DefectSeverity.Critical).ToList();
        return openCritical.Count == 0
            ? new GateEvaluation(NoOpenCriticalDefects, GateResult.Passed, "There are no open Critical defects.")
            : new GateEvaluation(NoOpenCriticalDefects, GateResult.Failed, $"Open Critical defects: {string.Join(", ", openCritical.Select(d => d.Title))}.");
    }

    private static GateEvaluation EvaluateNoFailedTests(IReadOnlyCollection<TestRun> latestRuns)
    {
        if (latestRuns.Count == 0)
        {
            return new GateEvaluation(NoFailedTestsOnLatestRuns, GateResult.Failed, "There are no latest test runs to check for failures.");
        }

        var failed = latestRuns.Sum(r => r.Failed);
        return failed == 0
            ? new GateEvaluation(NoFailedTestsOnLatestRuns, GateResult.Passed, "The latest run of each suite has no failed tests.")
            : new GateEvaluation(NoFailedTestsOnLatestRuns, GateResult.Failed, $"The latest runs have {failed} failed tests.");
    }
}
