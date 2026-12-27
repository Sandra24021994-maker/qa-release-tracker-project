using Microsoft.EntityFrameworkCore;
using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<TestRun> TestRuns => Set<TestRun>();
    public DbSet<Defect> Defects => Set<Defect>();
    public DbSet<DefectAttachment> DefectAttachments => Set<DefectAttachment>();
    public DbSet<ReleaseGate> ReleaseGates => Set<ReleaseGate>();
    public DbSet<ReleaseMetrics> ReleaseMetrics => Set<ReleaseMetrics>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Username).HasColumnName("username").HasMaxLength(80).IsRequired();
            entity.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(150).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(500).IsRequired();
            entity.Property(x => x.FailedLoginCount).HasColumnName("failed_login_count");
            entity.Property(x => x.LockoutUntil).HasColumnName("lockout_until");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("projects");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<Release>(entity =>
        {
            entity.ToTable("releases");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ProjectId).HasColumnName("project_id");
            entity.Property(x => x.Version).HasColumnName("version").HasMaxLength(50).IsRequired();
            entity.Property(x => x.TargetEnv).HasColumnName("target_env").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.ReleaseDate).HasColumnName("release_date");
            entity.HasIndex(x => new { x.ProjectId, x.Version }).IsUnique();
            entity.HasOne(x => x.Project).WithMany(x => x.Releases).HasForeignKey(x => x.ProjectId);
        });

        modelBuilder.Entity<TestRun>(entity =>
        {
            entity.ToTable("test_runs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ReleaseId).HasColumnName("release_id");
            entity.Property(x => x.SuiteName).HasColumnName("suite_name").HasMaxLength(150).IsRequired();
            entity.Property(x => x.TotalTests).HasColumnName("total_tests");
            entity.Property(x => x.Passed).HasColumnName("passed");
            entity.Property(x => x.Failed).HasColumnName("failed");
            entity.Property(x => x.Skipped).HasColumnName("skipped");
            entity.Property(x => x.DurationMs).HasColumnName("duration_ms");
            entity.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            entity.Ignore(x => x.PassRate);
            entity.HasOne(x => x.Release).WithMany(x => x.TestRuns).HasForeignKey(x => x.ReleaseId);
        });

        modelBuilder.Entity<Defect>(entity =>
        {
            entity.ToTable("defects");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ReleaseId).HasColumnName("release_id");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(250).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description");
            entity.Property(x => x.StepsToReproduce).HasColumnName("steps_to_reproduce");
            entity.Property(x => x.ExpectedResult).HasColumnName("expected_result");
            entity.Property(x => x.ActualResult).HasColumnName("actual_result");
            entity.Property(x => x.Severity).HasColumnName("severity").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.IsBlocker).HasColumnName("is_blocker");
            entity.Property(x => x.ExternalKey).HasColumnName("external_key").HasMaxLength(80);
            entity.HasOne(x => x.Release).WithMany(x => x.Defects).HasForeignKey(x => x.ReleaseId);
            entity.HasMany(x => x.Attachments).WithOne(x => x.Defect).HasForeignKey(x => x.DefectId);
        });

        modelBuilder.Entity<DefectAttachment>(entity =>
        {
            entity.ToTable("defect_attachments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.DefectId).HasColumnName("defect_id");
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
            entity.Property(x => x.StoredName).HasColumnName("stored_name").HasMaxLength(80).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(120).IsRequired();
            entity.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
            entity.Property(x => x.SizeBytes).HasColumnName("size_bytes");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<ReleaseGate>(entity =>
        {
            entity.ToTable("release_gates");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ReleaseId).HasColumnName("release_id");
            entity.Property(x => x.RuleName).HasColumnName("rule_name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Passed).HasColumnName("passed");
            entity.Property(x => x.EvaluatedAt).HasColumnName("evaluated_at");
            entity.HasOne(x => x.Release).WithMany(x => x.Gates).HasForeignKey(x => x.ReleaseId);
        });

        modelBuilder.Entity<ReleaseMetrics>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("v_release_metrics");
            entity.Property(x => x.ReleaseId).HasColumnName("release_id");
            entity.Property(x => x.ProjectId).HasColumnName("project_id");
            entity.Property(x => x.ProjectCode).HasColumnName("project_code");
            entity.Property(x => x.ProjectName).HasColumnName("project_name");
            entity.Property(x => x.Version).HasColumnName("version");
            entity.Property(x => x.TargetEnv).HasColumnName("target_env");
            entity.Property(x => x.Status).HasColumnName("status");
            entity.Property(x => x.TotalTests).HasColumnName("total_tests");
            entity.Property(x => x.Passed).HasColumnName("passed");
            entity.Property(x => x.Failed).HasColumnName("failed");
            entity.Property(x => x.Skipped).HasColumnName("skipped");
            entity.Property(x => x.PassRate).HasColumnName("pass_rate");
            entity.Property(x => x.OpenBlockers).HasColumnName("open_blockers");
            entity.Property(x => x.OpenDefects).HasColumnName("open_defects");
            entity.Property(x => x.FlakySuites).HasColumnName("flaky_suites");
            entity.Property(x => x.TestRunCount).HasColumnName("test_run_count");
        });
    }
}
