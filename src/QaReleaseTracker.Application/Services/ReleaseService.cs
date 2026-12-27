using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Domain.Rules;

namespace QaReleaseTracker.Application.Services;

public class ReleaseService
{
    private readonly IQaRepository _repository;

    public ReleaseService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ReleaseListItemDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var releases = await _repository.GetReleasesAsync(cancellationToken);
        var metrics = (await _repository.GetAllMetricsAsync(cancellationToken))
            .ToDictionary(m => m.ReleaseId);

        return releases.Select(release =>
        {
            metrics.TryGetValue(release.Id, out var metric);
            return new ReleaseListItemDto(
                release.Id,
                release.ProjectId,
                release.Project?.Code ?? string.Empty,
                release.Project?.Name ?? string.Empty,
                release.Version,
                release.TargetEnv,
                release.Status,
                release.ReleaseDate,
                metric is null || metric.TestRunCount == 0 ? null : metric.PassRate,
                metric?.OpenBlockers ?? 0,
                metric?.FlakySuites ?? 0);
        }).ToList();
    }

    public async Task<ReleaseDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var release = await _repository.GetReleaseDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Release {id} was not found.");

        return MapDetails(release);
    }

    public async Task<ReleaseDto> CreateAsync(CreateReleaseRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Version))
        {
            throw new ValidationException("Release version is required.");
        }

        var project = await _repository.GetProjectByIdAsync(request.ProjectId, cancellationToken)
            ?? throw new NotFoundException($"Project {request.ProjectId} was not found.");

        if (!Enum.IsDefined(request.TargetEnv))
        {
            throw new ValidationException("Target environment is invalid.");
        }

        var version = request.Version.Trim();
        if (version.Length > 50)
        {
            throw new ValidationException("Release version cannot exceed 50 characters.");
        }

        if (await _repository.ReleaseVersionExistsAsync(project.Id, version, cancellationToken: cancellationToken))
        {
            throw new DomainException($"Release {version} already exists for project {project.Code}.");
        }

        var release = new Release
        {
            ProjectId = project.Id,
            Version = version,
            TargetEnv = request.TargetEnv,
            Status = ReleaseStatus.Draft,
            ReleaseDate = request.ReleaseDate
        };

        _repository.AddRelease(release);
        await _repository.SaveChangesAsync(cancellationToken);

        return new ReleaseDto(release.Id, release.ProjectId, release.Version, release.TargetEnv, release.Status, release.ReleaseDate);
    }

    public async Task<ReleaseDto> UpdateAsync(int id, UpdateReleaseRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Version))
        {
            throw new ValidationException("Release version is required.");
        }

        var release = await _repository.GetReleaseAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Release {id} was not found.");

        if (release.Status is ReleaseStatus.Approved or ReleaseStatus.Released)
        {
            throw new DomainException("An approved or released version cannot be edited.");
        }

        if (!Enum.IsDefined(request.TargetEnv))
        {
            throw new ValidationException("Target environment is invalid.");
        }

        var version = request.Version.Trim();
        if (version.Length > 50)
        {
            throw new ValidationException("Release version cannot exceed 50 characters.");
        }

        if (await _repository.ReleaseVersionExistsAsync(release.ProjectId, version, release.Id, cancellationToken))
        {
            throw new DomainException($"Release {version} already exists for this project.");
        }

        release.Version = version;
        release.TargetEnv = request.TargetEnv;
        release.ReleaseDate = request.ReleaseDate;
        await _repository.SaveChangesAsync(cancellationToken);

        return new ReleaseDto(release.Id, release.ProjectId, release.Version, release.TargetEnv, release.Status, release.ReleaseDate);
    }

    public async Task<ReleaseDto> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        var release = await _repository.GetReleaseDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Release {id} was not found.");

        var evaluations = ReleaseGateRules.Evaluate(release);
        if (evaluations.Any(e => !e.Passed))
        {
            throw new DomainException("A release cannot be approved until every gate passes on the current results.");
        }

        release.Approve();
        await _repository.SaveChangesAsync(cancellationToken);

        return new ReleaseDto(release.Id, release.ProjectId, release.Version, release.TargetEnv, release.Status, release.ReleaseDate);
    }

    internal static ReleaseDetailsDto MapDetails(Release release) =>
        new(
            release.Id,
            release.ProjectId,
            release.Project?.Code ?? string.Empty,
            release.Project?.Name ?? string.Empty,
            release.Version,
            release.TargetEnv,
            release.Status,
            release.ReleaseDate,
            release.TestRuns
                .OrderByDescending(t => t.ExecutedAt)
                .Select(t => new TestRunDto(t.Id, t.ReleaseId, t.SuiteName, t.TotalTests, t.Passed, t.Failed, t.Skipped, t.DurationMs, t.ExecutedAt, t.PassRate))
                .ToList(),
            release.Defects
                .OrderByDescending(d => d.IsBlocker)
                .ThenBy(d => d.Title)
                .Select(DefectMapper.ToDto)
                .ToList(),
            ReleaseGateRules.Evaluate(release)
                .OrderBy(e => e.RuleName)
                .Select(e =>
                {
                    var stored = release.Gates.FirstOrDefault(g => g.RuleName == e.RuleName);
                    return new ReleaseGateDto(
                        stored?.Id ?? 0,
                        e.RuleName,
                        e.Passed,
                        stored?.EvaluatedAt ?? DateTime.UtcNow,
                        e.Reason);
                })
                .ToList());
}
