using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Rules;

public sealed class NoOpenCriticalDefectsRule : ReleaseGateRule
{
    public override string Name => ReleaseGateRules.NoOpenCriticalDefects;

    public override GateEvaluation Evaluate(Release release)
    {
        var openCritical = release.Defects
            .Where(d => d.IsOpen() && d.Severity == DefectSeverity.Critical)
            .ToList();

        return openCritical.Count == 0
            ? Pass("There are no open Critical defects.")
            : Fail($"Open Critical defects: {string.Join(", ", openCritical.Select(d => d.Title))}.");
    }
}
