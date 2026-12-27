using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Domain.Rules;

namespace QaReleaseTracker.Application.Services;

public class ReleaseEvaluationService
{
    private readonly IQaRepository _repository;

    public ReleaseEvaluationService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<EvaluateReleaseResultDto> EvaluateAsync(int releaseId, CancellationToken cancellationToken = default)
    {
        EvaluateReleaseResultDto? result = null;

        await _repository.ExecuteInTransactionAsync(async ct =>
        {
            var release = await _repository.GetReleaseDetailsAsync(releaseId, ct)
                ?? throw new NotFoundException($"Release {releaseId} was not found.");

            var evaluations = ReleaseGateRules.Evaluate(release);
            var evaluatedAt = DateTime.UtcNow;
            var gates = evaluations.Select(e => new ReleaseGate
            {
                ReleaseId = release.Id,
                RuleName = e.RuleName,
                Passed = e.Passed,
                EvaluatedAt = evaluatedAt
            }).ToList();

            await _repository.ReplaceGatesAsync(release.Id, gates, ct);
            release.ApplyEvaluation(evaluations.All(e => e.Passed));
            await _repository.SaveChangesAsync(ct);

            var metrics = await _repository.GetMetricsAsync(release.Id, ct);
            var score = ReleaseGateRules.CalculateReadinessScore(release, metrics);

            result = new EvaluateReleaseResultDto(
                release.Id,
                release.Status,
                score,
                evaluations.Select((e, i) => new ReleaseGateDto(gates[i].Id, e.RuleName, e.Passed, evaluatedAt, e.Reason)).ToList(),
                ReleaseGateRules.BlockingReasons(evaluations));
        }, cancellationToken);

        return result!;
    }
}
