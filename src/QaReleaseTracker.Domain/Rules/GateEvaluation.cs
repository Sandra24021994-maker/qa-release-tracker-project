using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Domain.Rules;

public sealed record GateEvaluation(
    string RuleName,
    GateResult Result,
    string Reason)
{
    public bool Passed => Result == GateResult.Passed;
}
