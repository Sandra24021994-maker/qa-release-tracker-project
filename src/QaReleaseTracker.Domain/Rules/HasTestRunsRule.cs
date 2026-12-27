using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Domain.Rules;

public sealed class HasTestRunsRule : ReleaseGateRule
{
    public override string Name => ReleaseGateRules.HasTestRuns;

    public override GateEvaluation Evaluate(Release release) =>
        release.TestRuns.Count > 0
            ? Pass("At least one test run exists.")
            : Fail("This release has no test runs.");
}
