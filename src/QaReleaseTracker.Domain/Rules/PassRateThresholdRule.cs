using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Domain.Rules;

public sealed class PassRateThresholdRule : ReleaseGateRule
{
    public override string Name => ReleaseGateRules.PassRateThreshold;

    public override GateEvaluation Evaluate(Release release)
    {
        var latestRuns = LatestRunsBySuite(release);
        if (latestRuns.Count == 0)
        {
            return Fail("Pass rate cannot be calculated because there are no tests.");
        }

        var total = latestRuns.Sum(r => r.TotalTests);
        var passed = latestRuns.Sum(r => r.Passed);
        var passRate = total == 0 ? 0 : Math.Round(passed * 100m / total, 2);

        return passRate >= ReleaseGateRules.MinimumPassRate
            ? Pass($"Pass rate {passRate}% meets the {ReleaseGateRules.MinimumPassRate}% threshold.")
            : Fail($"Pass rate {passRate}% is below the {ReleaseGateRules.MinimumPassRate}% threshold.");
    }
}
