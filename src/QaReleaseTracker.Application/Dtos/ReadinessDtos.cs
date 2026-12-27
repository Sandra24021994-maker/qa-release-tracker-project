using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Application.Dtos;

public sealed record ReleaseGateDto(
    int Id,
    string RuleName,
    bool Passed,
    DateTime EvaluatedAt,
    string? Reason);

public sealed record EvaluateReleaseResultDto(
    int ReleaseId,
    ReleaseStatus Status,
    decimal Score,
    IReadOnlyList<ReleaseGateDto> Gates,
    IReadOnlyList<string> BlockingReasons);

public sealed record ReadinessReportDto(
    int ReleaseId,
    string ProjectCode,
    string Version,
    string TargetEnv,
    ReleaseStatus Status,
    decimal Score,
    decimal? PassRate,
    int OpenBlockers,
    int OpenDefects,
    int FlakySuites,
    int TestRunCount,
    IReadOnlyList<string> BlockingReasons,
    IReadOnlyList<ReleaseGateDto> Gates,
    DateTime GeneratedAt);
