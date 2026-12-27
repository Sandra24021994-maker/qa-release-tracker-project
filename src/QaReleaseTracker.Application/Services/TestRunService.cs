using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Enums;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Application.Services;

public class TestRunService
{
    private readonly IQaRepository _repository;

    public TestRunService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<TestRunDto> IngestAsync(CreateTestRunRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCounts(request.SuiteName, request.TotalTests, request.Passed, request.Failed, request.Skipped, request.DurationMs);

        var release = await _repository.GetReleaseAsync(request.ReleaseId, cancellationToken)
            ?? throw new NotFoundException($"Release {request.ReleaseId} was not found.");

        if (release.Status is ReleaseStatus.Approved or ReleaseStatus.Released)
        {
            throw new DomainException("Test runs cannot be added to an approved or released version.");
        }

        var testRun = new TestRun
        {
            ReleaseId = release.Id,
            SuiteName = request.SuiteName.Trim(),
            TotalTests = request.TotalTests,
            Passed = request.Passed,
            Failed = request.Failed,
            Skipped = request.Skipped,
            DurationMs = request.DurationMs,
            ExecutedAt = request.ExecutedAt ?? DateTime.UtcNow
        };

        if (release.Status == ReleaseStatus.Draft)
        {
            release.Status = ReleaseStatus.InTesting;
        }
        else
        {
            release.MarkInTestingAfterChange();
        }

        _repository.AddTestRun(testRun);
        await _repository.SaveChangesAsync(cancellationToken);

        return Map(testRun);
    }

    public async Task<TestRunDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var testRun = await _repository.GetTestRunAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Test run {id} was not found.");

        return Map(testRun);
    }

    public async Task<TestRunDto> UpdateAsync(int id, UpdateTestRunRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCounts(request.SuiteName, request.TotalTests, request.Passed, request.Failed, request.Skipped, request.DurationMs);

        var testRun = await _repository.GetTestRunAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Test run {id} was not found.");

        var release = testRun.Release
            ?? throw new NotFoundException($"Release {testRun.ReleaseId} was not found.");

        if (release.Status is ReleaseStatus.Approved or ReleaseStatus.Released)
        {
            throw new DomainException("Test runs cannot be changed on an approved or released version.");
        }

        testRun.SuiteName = request.SuiteName.Trim();
        testRun.TotalTests = request.TotalTests;
        testRun.Passed = request.Passed;
        testRun.Failed = request.Failed;
        testRun.Skipped = request.Skipped;
        testRun.DurationMs = request.DurationMs;
        release.MarkInTestingAfterChange();

        await _repository.SaveChangesAsync(cancellationToken);
        return Map(testRun);
    }

    private static void ValidateCounts(string suiteName, int totalTests, int passed, int failed, int skipped, int durationMs)
    {
        if (string.IsNullOrWhiteSpace(suiteName))
        {
            throw new ValidationException("Suite name is required.");
        }

        if (suiteName.Trim().Length > 150)
        {
            throw new ValidationException("Suite name cannot exceed 150 characters.");
        }

        if (durationMs < 0)
        {
            throw new ValidationException("Duration cannot be negative.");
        }

        if (totalTests < 0 || passed < 0 || failed < 0 || skipped < 0)
        {
            throw new ValidationException("Test counts cannot be negative.");
        }

        if (totalTests == 0)
        {
            throw new ValidationException("Total tests must be greater than 0.");
        }

        if ((long)passed + failed + skipped != totalTests)
        {
            throw new ValidationException("Passed + Failed + Skipped must equal TotalTests.");
        }
    }

    private static TestRunDto Map(TestRun testRun) =>
        new(
            testRun.Id,
            testRun.ReleaseId,
            testRun.SuiteName,
            testRun.TotalTests,
            testRun.Passed,
            testRun.Failed,
            testRun.Skipped,
            testRun.DurationMs,
            testRun.ExecutedAt,
            testRun.PassRate);
}
