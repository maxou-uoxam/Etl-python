using EtlManager.Core.Enums;
using EtlManager.Core.Models;

namespace EtlManager.Core.Interfaces;

public interface IProjectRepository
{
    Task<List<EtlProject>> GetAllAsync(CancellationToken ct = default);
    Task<EtlProject?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<EtlProject> CreateAsync(EtlProject project, CancellationToken ct = default);
    Task<EtlProject> UpdateAsync(EtlProject project, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task<List<EtlProject>> SearchAsync(string searchTerm, CancellationToken ct = default);
}

public interface IExecutionRepository
{
    Task<List<ExecutionRun>> GetByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<ExecutionRun?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ExecutionRun> CreateAsync(ExecutionRun run, CancellationToken ct = default);
    Task<ExecutionRun> UpdateAsync(ExecutionRun run, CancellationToken ct = default);
    Task<List<ExecutionRun>> GetRecentAsync(int count = 20, CancellationToken ct = default);
}

public interface IProjectService
{
    Task<List<EtlProject>> GetAllProjectsAsync(CancellationToken ct = default);
    Task<EtlProject?> GetProjectAsync(Guid id, CancellationToken ct = default);
    Task<EtlProject> CreateProjectAsync(EtlProject project, CancellationToken ct = default);
    Task<EtlProject> UpdateProjectAsync(EtlProject project, CancellationToken ct = default);
    Task DeleteProjectAsync(Guid id, CancellationToken ct = default);
    Task<string> ExportToYamlAsync(Guid projectId, CancellationToken ct = default);
    Task<EtlProject> ImportFromYamlAsync(string yaml, CancellationToken ct = default);
    Task SaveProjectFilesAsync(EtlProject project, string outputPath, CancellationToken ct = default);
    Task<List<ValidationResult>> ValidateProjectAsync(EtlProject project, CancellationToken ct = default);
}

public interface IEtlExecutionService
{
    Task<ExecutionRun> ExecuteAsync(Guid projectId, Enums.Environment environment,
        bool isDryRun = false, CancellationToken ct = default);
    Task<ExecutionRun> ExecuteStepAsync(Guid projectId, Enums.Environment environment,
        PipelineStepType step, bool isDryRun = false, CancellationToken ct = default);
    Task CancelAsync(Guid executionRunId, CancellationToken ct = default);
    event EventHandler<ExecutionProgressEventArgs>? ProgressChanged;
    event EventHandler<LogEntry>? LogEntryAdded;
}

public interface ICsvAnalysisService
{
    Task<CsvAnalysisResult> AnalyzeAsync(string filePath, CsvIngestionStep config,
        CancellationToken ct = default);
    Task<List<string[]>> GetPreviewAsync(string filePath, CsvIngestionStep config,
        int pageNumber, int pageSize, CancellationToken ct = default);
    Task<long> CountRowsAsync(string filePath, CancellationToken ct = default);
}

public interface ICodeGeneratorService
{
    string GenerateStagingCreateTable(StagingStep step, string fullTableName);
    string GenerateStagingInsert(StagingStep step, CsvIngestionStep csv);
    string GenerateOdsCreateTable(OdsStep step, string fullTableName);
    string GenerateOdsTransformation(OdsStep step, string stagingTable, string odsTable);
    string GenerateDimensionMerge(DimensionStep dimension);
    string GenerateFactInsert(FactStep fact);
    string GenerateFullPipeline(EtlProject project, Enums.Environment environment);
}

public interface IDocumentationService
{
    Task<ProjectDocumentation> GenerateDocumentationAsync(EtlProject project,
        CancellationToken ct = default);
    Task<string> GenerateMermaidDiagramAsync(EtlProject project, CancellationToken ct = default);
    Task<string> GenerateDataLineageMarkdownAsync(EtlProject project, CancellationToken ct = default);
    Task ExportToExcelAsync(List<DataDictionaryEntry> entries, string outputPath,
        CancellationToken ct = default);
}

public interface IConnectionService
{
    Task<bool> TestConnectionAsync(SqlServerConnection connection, CancellationToken ct = default);
    Task<List<string>> GetTablesAsync(SqlServerConnection connection, string schema,
        CancellationToken ct = default);
    Task<List<string>> GetColumnsAsync(SqlServerConnection connection, string schema,
        string tableName, CancellationToken ct = default);
    Task<DataDictionaryEntry[]> GetDataDictionaryAsync(SqlServerConnection connection,
        string schema, string tableName, CancellationToken ct = default);
}

public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

public interface IYamlSerializationService
{
    string Serialize<T>(T obj);
    T Deserialize<T>(string yaml);
}

// DTOs / Result types
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string PropertyName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
}

public class CsvAnalysisResult
{
    public bool Success { get; set; }
    public List<CsvColumnDefinition> Columns { get; set; } = new();
    public long RowCount { get; set; }
    public string DetectedDelimiter { get; set; } = string.Empty;
    public string DetectedEncoding { get; set; } = string.Empty;
    public bool HasHeaders { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string[]> SampleRows { get; set; } = new();
}

public class ExecutionProgressEventArgs : EventArgs
{
    public Guid ExecutionRunId { get; set; }
    public PipelineStepType CurrentStep { get; set; }
    public string StepName { get; set; } = string.Empty;
    public int ProgressPercent { get; set; }
    public long? RowsProcessed { get; set; }
    public string? StatusMessage { get; set; }
}
