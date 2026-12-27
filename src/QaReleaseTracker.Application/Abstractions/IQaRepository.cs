using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Application.Abstractions;

public interface IQaRepository
{
    Task<AppUser?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> HasUsersAsync(CancellationToken cancellationToken = default);
    void AddUser(AppUser user);

    Task<List<Project>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<Project?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Project?> GetProjectByCodeAsync(string code, CancellationToken cancellationToken = default);
    void AddProject(Project project);

    Task<List<Release>> GetReleasesAsync(CancellationToken cancellationToken = default);
    Task<Release?> GetReleaseAsync(int id, CancellationToken cancellationToken = default);
    Task<Release?> GetReleaseDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ReleaseVersionExistsAsync(int projectId, string version, int? excludeReleaseId = null, CancellationToken cancellationToken = default);
    void AddRelease(Release release);

    Task<TestRun?> GetTestRunAsync(int id, CancellationToken cancellationToken = default);
    void AddTestRun(TestRun testRun);

    Task<Defect?> GetDefectAsync(int id, CancellationToken cancellationToken = default);
    void AddDefect(Defect defect);
    Task<DefectAttachment?> GetAttachmentAsync(int id, CancellationToken cancellationToken = default);
    void AddAttachment(DefectAttachment attachment);
    void RemoveAttachment(DefectAttachment attachment);

    Task ReplaceGatesAsync(int releaseId, IEnumerable<ReleaseGate> gates, CancellationToken cancellationToken = default);

    Task<ReleaseMetrics?> GetMetricsAsync(int releaseId, CancellationToken cancellationToken = default);
    Task<List<ReleaseMetrics>> GetAllMetricsAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
