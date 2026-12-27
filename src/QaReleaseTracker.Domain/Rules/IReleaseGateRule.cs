using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Domain.Rules;

public interface IReleaseGateRule
{
    string Name { get; }

    GateEvaluation Evaluate(Release release);
}
