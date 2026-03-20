using EtlManager.Core.Enums;

namespace EtlManager.Core.Models;

/// <summary>
/// Records each pipeline execution run with detailed step logs.
/// </summary>
public class ExecutionRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public Enums.Environment TargetEnvironment { get; set; }
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? SourceFile { get; set; }
    public long? SourceRowCount { get; set; }
    public long? ProcessedRowCount { get; set; }
    public long? ErrorRowCount { get; set; }
    public bool IsDryRun { get; set; }
    public string? ErrorMessage { get; set; }
    public List<StepExecutionLog> StepLogs { get; set; } = new();

    public TimeSpan? Duration => CompletedAt.HasValue
        ? CompletedAt.Value - StartedAt
        : null;
}

public class StepExecutionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExecutionRunId { get; set; }
    public PipelineStepType StepType { get; set; }
    public string StepName { get; set; } = string.Empty;
    public ExecutionStatus Status { get; set; } = ExecutionStatus.NotStarted;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public long? RowsProcessed { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SqlStatement { get; set; }
    public List<LogEntry> Entries { get; set; } = new();
}

public class LogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Enums.LogLevel Level { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? Category { get; set; }
    public Dictionary<string, string> Properties { get; set; } = new();
}

/// <summary>
/// Represents a project modification for history tracking.
/// </summary>
public class ProjectHistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
    public string ChangeDescription { get; set; } = string.Empty;
    public string? BeforeSnapshot { get; set; }  // JSON snapshot
    public string? AfterSnapshot { get; set; }   // JSON snapshot
    public string? GitCommitHash { get; set; }
}
