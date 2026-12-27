using QaReleaseTracker.Domain.Enums;

namespace QaReleaseTracker.Application.Dtos;

public sealed record ReleaseListItemDto(
    int Id,
    int ProjectId,
    string ProjectCode,
    string ProjectName,
    string Version,
    TargetEnvironment TargetEnv,
    ReleaseStatus Status,
    DateOnly? ReleaseDate,
    decimal? PassRate,
    int OpenBlockers,
    int FlakySuites);

public sealed record ReleaseDetailsDto(
    int Id,
    int ProjectId,
    string ProjectCode,
    string ProjectName,
    string Version,
    TargetEnvironment TargetEnv,
    ReleaseStatus Status,
    DateOnly? ReleaseDate,
    IReadOnlyList<TestRunDto> TestRuns,
    IReadOnlyList<DefectDto> Defects,
    IReadOnlyList<ReleaseGateDto> Gates);

public sealed record CreateReleaseRequest(
    int ProjectId,
    string Version,
    TargetEnvironment TargetEnv,
    DateOnly? ReleaseDate);

public sealed record UpdateReleaseRequest(
    string Version,
    TargetEnvironment TargetEnv,
    DateOnly? ReleaseDate);

public sealed record ReleaseDto(
    int Id,
    int ProjectId,
    string Version,
    TargetEnvironment TargetEnv,
    ReleaseStatus Status,
    DateOnly? ReleaseDate);
