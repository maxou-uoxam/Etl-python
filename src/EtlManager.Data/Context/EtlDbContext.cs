using EtlManager.Core.Models;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace EtlManager.Data.Context;

/// <summary>
/// Local SQLite database for storing ETL project configurations and execution history.
/// The full project model is stored as JSON in the ProjectJson column for simplicity
/// while keeping indexes on key fields for fast queries.
/// </summary>
public class EtlDbContext : DbContext
{
    public EtlDbContext(DbContextOptions<EtlDbContext> options) : base(options) { }

    public DbSet<ProjectEntity> Projects => Set<ProjectEntity>();
    public DbSet<ExecutionRunEntity> ExecutionRuns => Set<ExecutionRunEntity>();
    public DbSet<ProjectHistoryEntity> ProjectHistory => Set<ProjectHistoryEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProjectJson).HasColumnType("TEXT");
        });

        modelBuilder.Entity<ExecutionRunEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ProjectId);
            entity.HasIndex(e => e.StartedAt);
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ExecutionJson).HasColumnType("TEXT");
            entity.HasOne<ProjectEntity>()
                .WithMany()
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProjectHistoryEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ProjectId);
            entity.HasIndex(e => e.ModifiedAt);
            entity.Property(e => e.Id).ValueGeneratedNever();
        });
    }
}

// Flat entities optimized for SQLite storage
public class ProjectEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public string Status { get; set; } = "Draft";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string SourceProduct { get; set; } = string.Empty;
    public string Tags { get; set; } = "[]";  // JSON array
    public string ProjectJson { get; set; } = string.Empty;  // Full model serialized
}

public class ExecutionRunEntity
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string Status { get; set; } = "NotStarted";
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? SourceFile { get; set; }
    public long? SourceRowCount { get; set; }
    public long? ProcessedRowCount { get; set; }
    public bool IsDryRun { get; set; }
    public string? ErrorMessage { get; set; }
    public string ExecutionJson { get; set; } = string.Empty;  // Full run details
}

public class ProjectHistoryEntity
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public DateTime ModifiedAt { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public string ChangeDescription { get; set; } = string.Empty;
    public string? BeforeSnapshot { get; set; }
    public string? AfterSnapshot { get; set; }
    public string? GitCommitHash { get; set; }
}
