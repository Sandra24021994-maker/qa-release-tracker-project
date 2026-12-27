using System.Globalization;
using System.Text;
using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Exceptions;
using QaReleaseTracker.Domain.Rules;

namespace QaReleaseTracker.Application.Services;

public class ReadinessService
{
    private readonly IQaRepository _repository;

    public ReadinessService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<ReadinessReportDto> GetAsync(int releaseId, CancellationToken cancellationToken = default)
    {
        var release = await _repository.GetReleaseDetailsAsync(releaseId, cancellationToken)
            ?? throw new NotFoundException($"Release {releaseId} was not found.");

        var metrics = await _repository.GetMetricsAsync(releaseId, cancellationToken);
        var evaluations = ReleaseGateRules.Evaluate(release);
        var score = ReleaseGateRules.CalculateReadinessScore(release, metrics);
        var testRunCount = metrics?.TestRunCount ?? release.TestRuns.Count;
        decimal? passRate = testRunCount == 0 ? null : metrics?.PassRate ?? 0;

        var gates = evaluations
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
            .OrderBy(g => g.RuleName)
            .ToList();

        return new ReadinessReportDto(
            release.Id,
            release.Project?.Code ?? metrics?.ProjectCode ?? string.Empty,
            release.Version,
            release.TargetEnv.ToString(),
            release.Status,
            score,
            passRate,
            metrics?.OpenBlockers ?? release.Defects.Count(d => d.IsBlocker && d.IsOpen()),
            metrics?.OpenDefects ?? release.Defects.Count(d => d.IsOpen()),
            metrics?.FlakySuites ?? ReleaseGateRules.CountFlakySuites(release.TestRuns),
            testRunCount,
            ReleaseGateRules.BlockingReasons(evaluations),
            gates,
            DateTime.UtcNow);
    }

    public async Task<string> ExportCsvAsync(int releaseId, CancellationToken cancellationToken = default)
    {
        var report = await GetAsync(releaseId, cancellationToken);
        var csv = new StringBuilder();
        csv.AppendLine("release_id,project_code,version,target_env,status,score,pass_rate,open_blockers,open_defects,flaky_suites,test_run_count,blocking_reasons");
        csv.AppendLine(string.Join(',',
            report.ReleaseId,
            Csv(report.ProjectCode),
            Csv(report.Version),
            Csv(report.TargetEnv),
            report.Status,
            report.Score.ToString(CultureInfo.InvariantCulture),
            report.PassRate is null ? "-" : report.PassRate.Value.ToString(CultureInfo.InvariantCulture),
            report.OpenBlockers,
            report.OpenDefects,
            report.FlakySuites,
            report.TestRunCount,
            Csv(string.Join(" | ", report.BlockingReasons))));

        csv.AppendLine();
        csv.AppendLine("rule_name,passed,evaluated_at,reason");
        foreach (var gate in report.Gates)
        {
            csv.AppendLine(string.Join(',',
                Csv(gate.RuleName),
                gate.Passed,
                gate.EvaluatedAt.ToString("O", CultureInfo.InvariantCulture),
                Csv(gate.Reason ?? string.Empty)));
        }

        return csv.ToString();
    }

    private static string Csv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
