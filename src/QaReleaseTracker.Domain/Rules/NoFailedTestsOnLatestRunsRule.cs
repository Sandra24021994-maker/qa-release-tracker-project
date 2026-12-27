using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Domain.Rules;

public sealed class NoFailedTestsOnLatestRunsRule : ReleaseGateRule
{
    public override string Name => ReleaseGateRules.NoFailedTestsOnLatestRuns;

    public override GateEvaluation Evaluate(Release release)
    {
        var latestRuns = LatestRunsBySuite(release);
        if (latestRuns.Count == 0)
        {
            return Fail("There are no latest test runs to check for failures.");
        }

        var failed = latestRuns.Sum(r => r.Failed);
        return failed == 0
            ? Pass("The latest run of each suite has no failed tests.")
            : Fail($"The latest runs have {failed} failed tests.");
    }
}
