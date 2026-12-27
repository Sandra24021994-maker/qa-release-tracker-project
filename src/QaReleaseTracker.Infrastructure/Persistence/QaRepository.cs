using Microsoft.EntityFrameworkCore;
using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Infrastructure.Persistence;

public class QaRepository : IQaRepository
{
    private readonly AppDbContext _db;

    public QaRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<AppUser?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Username == username.ToLower(), cancellationToken);

    public Task<bool> HasUsersAsync(CancellationToken cancellationToken = default) =>
        _db.Users.AnyAsync(cancellationToken);

    public void AddUser(AppUser user) => _db.Users.Add(user);

    public Task<List<Project>> GetProjectsAsync(CancellationToken cancellationToken = default) =>
        _db.Projects.AsNoTracking().OrderBy(p => p.Name).ToListAsync(cancellationToken);

    public Task<Project?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Projects.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Project?> GetProjectByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _db.Projects.FirstOrDefaultAsync(p => p.Code == code, cancellationToken);

    public void AddProject(Project project) => _db.Projects.Add(project);

    public Task<List<Release>> GetReleasesAsync(CancellationToken cancellationToken = default) =>
        _db.Releases
            .AsNoTracking()
            .Include(r => r.Project)
            .OrderBy(r => r.Project!.Code)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

    public Task<Release?> GetReleaseAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Releases.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Release?> GetReleaseDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Releases
            .Include(r => r.Project)
            .Include(r => r.TestRuns)
            .Include(r => r.Defects)
                .ThenInclude(d => d.Attachments)
            .Include(r => r.Gates)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ReleaseVersionExistsAsync(int projectId, string version, int? excludeReleaseId = null, CancellationToken cancellationToken = default) =>
        _db.Releases.AnyAsync(
            r => r.ProjectId == projectId && r.Version == version && (excludeReleaseId == null || r.Id != excludeReleaseId),
            cancellationToken);

    public void AddRelease(Release release) => _db.Releases.Add(release);

    public Task<TestRun?> GetTestRunAsync(int id, CancellationToken cancellationToken = default) =>
        _db.TestRuns.Include(t => t.Release).FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public void AddTestRun(TestRun testRun) => _db.TestRuns.Add(testRun);

    public Task<Defect?> GetDefectAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Defects
            .Include(d => d.Release)
            .Include(d => d.Attachments)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public void AddDefect(Defect defect) => _db.Defects.Add(defect);

    public Task<DefectAttachment?> GetAttachmentAsync(int id, CancellationToken cancellationToken = default) =>
        _db.DefectAttachments
            .Include(a => a.Defect)
                .ThenInclude(d => d!.Release)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public void AddAttachment(DefectAttachment attachment) => _db.DefectAttachments.Add(attachment);

    public void RemoveAttachment(DefectAttachment attachment) => _db.DefectAttachments.Remove(attachment);

    public async Task ReplaceGatesAsync(int releaseId, IEnumerable<ReleaseGate> gates, CancellationToken cancellationToken = default)
    {
        var existing = await _db.ReleaseGates.Where(g => g.ReleaseId == releaseId).ToListAsync(cancellationToken);
        _db.ReleaseGates.RemoveRange(existing);
        await _db.ReleaseGates.AddRangeAsync(gates, cancellationToken);
    }

    public Task<ReleaseMetrics?> GetMetricsAsync(int releaseId, CancellationToken cancellationToken = default) =>
        _db.ReleaseMetrics.AsNoTracking().FirstOrDefaultAsync(m => m.ReleaseId == releaseId, cancellationToken);

    public Task<List<ReleaseMetrics>> GetAllMetricsAsync(CancellationToken cancellationToken = default) =>
        _db.ReleaseMetrics.AsNoTracking().ToListAsync(cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
