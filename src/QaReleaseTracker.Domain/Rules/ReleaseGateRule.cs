using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Rules;

public abstract class ReleaseGateRule : IReleaseGateRule
{
    public abstract string Name { get; }

    public abstract GateEvaluation Evaluate(Release release);

    protected GateEvaluation Pass(string reason) =>
        new(Name, GateResult.Passed, reason);

    protected GateEvaluation Fail(string reason) =>
        new(Name, GateResult.Failed, reason);

    protected static List<TestRun> LatestRunsBySuite(Release release) =>
        release.TestRuns
            .GroupBy(r => r.SuiteName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(x => x.ExecutedAt).ThenByDescending(x => x.Id).First())
            .ToList();
}
