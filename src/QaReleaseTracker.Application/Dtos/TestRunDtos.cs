namespace QaReleaseTracker.Application.Dtos;

public sealed record TestRunDto(
    int Id,
    int ReleaseId,
    string SuiteName,
    int TotalTests,
    int Passed,
    int Failed,
    int Skipped,
    int DurationMs,
    DateTime ExecutedAt,
    decimal PassRate);

public sealed record CreateTestRunRequest(
    int ReleaseId,
    string SuiteName,
    int TotalTests,
    int Passed,
    int Failed,
    int Skipped,
    int DurationMs,
    DateTime? ExecutedAt);

public sealed record UpdateTestRunRequest(
    string SuiteName,
    int TotalTests,
    int Passed,
    int Failed,
    int Skipped,
    int DurationMs);
