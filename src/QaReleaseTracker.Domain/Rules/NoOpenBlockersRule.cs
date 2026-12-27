using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Domain.Rules;

public sealed class NoOpenBlockersRule : ReleaseGateRule
{
    public override string Name => ReleaseGateRules.NoOpenBlockers;

    public override GateEvaluation Evaluate(Release release)
    {
        var openBlockers = release.Defects.Where(d => d.IsBlocker && d.IsOpen()).ToList();
        return openBlockers.Count == 0
            ? Pass("There are no open blocker defects.")
            : Fail($"Open blocker defects: {string.Join(", ", openBlockers.Select(d => d.Title))}.");
    }
}
