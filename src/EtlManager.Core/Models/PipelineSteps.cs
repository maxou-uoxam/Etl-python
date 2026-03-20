using EtlManager.Core.Enums;

namespace EtlManager.Core.Models;

// ============================================================
// STEP 1 - CSV Ingestion
// ============================================================
public class CsvIngestionStep
{
    public bool IsEnabled { get; set; } = true;
    public string FilePattern { get; set; } = "*.csv";
    public CsvDelimiter Delimiter { get; set; } = CsvDelimiter.Semicolon;
    public string CustomDelimiter { get; set; } = string.Empty;
    public FileEncoding Encoding { get; set; } = FileEncoding.UTF8;
    public bool HasHeaders { get; set; } = true;
    public int SkipRows { get; set; } = 0;
    public int PreviewRowCount { get; set; } = 100;
    public bool AutoDetectFormat { get; set; } = true;
    public List<CsvColumnDefinition> DetectedColumns { get; set; } = new();
    public List<ValidationRule> ValidationRules { get; set; } = new();
}

public class CsvColumnDefinition
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DetectedType { get; set; } = "string";
    public int MaxLength { get; set; }
    public bool IsNullable { get; set; } = true;
    public string? SampleValue { get; set; }
}

public class ValidationRule
{
    public string RuleName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public string Expression { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

// ============================================================
// STEP 2 - Staging Load
// ============================================================
public class StagingStep
{
    public bool IsEnabled { get; set; } = true;
    public string TableName { get; set; } = string.Empty;
    public string Schema { get; set; } = "sta";
    public bool TruncateBeforeLoad { get; set; } = true;
    public bool CreateTableIfNotExists { get; set; } = true;
    public int BatchSize { get; set; } = 10000;
    public List<StagingColumnMapping> Columns { get; set; } = new();
    public List<string> ErrorActions { get; set; } = new();
}

public class StagingColumnMapping
{
    public string SourceColumnName { get; set; } = string.Empty;
    public string TargetColumnName { get; set; } = string.Empty;
    public string DataType { get; set; } = "VARCHAR(4000)";
    public bool IsSelected { get; set; } = true;
    public bool IsNullable { get; set; } = true;
    public int SortOrder { get; set; }
}

// ============================================================
// STEP 3 - ODS Transformation
// ============================================================
public class OdsStep
{
    public bool IsEnabled { get; set; } = true;
    public string TableName { get; set; } = string.Empty;
    public string Schema { get; set; } = "ods";
    public bool CreateTableIfNotExists { get; set; } = true;
    public TransformationLanguage FilterLanguage { get; set; } = TransformationLanguage.SQL;
    public string? FilterExpression { get; set; }
    public List<OdsColumnMapping> Columns { get; set; } = new();
    public List<IndexDefinition> Indexes { get; set; } = new();
    public List<CalculatedColumn> CalculatedColumns { get; set; } = new();
}

public class OdsColumnMapping
{
    public string SourceColumn { get; set; } = string.Empty;
    public string TargetColumn { get; set; } = string.Empty;
    public DataType DetectedType { get; set; } = DataType.NVarChar;
    public int Size { get; set; } = 255;
    public int Precision { get; set; }
    public int Scale { get; set; }
    public bool IsNullable { get; set; } = true;
    public bool IsSelected { get; set; } = true;
    public string? Transformation { get; set; }
    public TransformationLanguage? TransformationLanguage { get; set; }
    public string? OriginalName { get; set; }
    public bool IsCalculated { get; set; }
    public int SortOrder { get; set; }
}

public class CalculatedColumn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DataType DataType { get; set; } = DataType.NVarChar;
    public int Size { get; set; } = 255;
    public TransformationLanguage Language { get; set; } = TransformationLanguage.SQL;
    public string Expression { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class IndexDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public IndexType Type { get; set; } = IndexType.NonClustered;
    public List<string> Columns { get; set; } = new();
    public bool IsUnique { get; set; }
    public bool IsPrimaryKey { get; set; }
    public List<string> IncludedColumns { get; set; } = new();
    public bool IsSuggested { get; set; }
}

// ============================================================
// STEP 4 - Dimension
// ============================================================
public class DimensionStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DimensionName { get; set; } = string.Empty;
    public string Schema { get; set; } = "dim";
    public string SourceSchema { get; set; } = "ods";
    public string SourceTable { get; set; } = string.Empty;
    public bool HasSurrogateKey { get; set; } = true;
    public string SurrogateKeyName { get; set; } = "SK";
    public DimensionLoadMode LoadMode { get; set; } = DimensionLoadMode.Merge;
    public List<string> BusinessKeys { get; set; } = new();
    public List<string> MonitoredColumns { get; set; } = new();
    public List<DimensionColumnMapping> Columns { get; set; } = new();
    public string? GeneratedMergeStatement { get; set; }
    public int SortOrder { get; set; }
}

public class DimensionColumnMapping
{
    public string SourceColumn { get; set; } = string.Empty;
    public string TargetColumn { get; set; } = string.Empty;
    public DataType DataType { get; set; } = DataType.NVarChar;
    public int Size { get; set; } = 255;
    public bool IsNullable { get; set; } = true;
    public ColumnRole Role { get; set; } = ColumnRole.Attribute;
    public bool IsSelected { get; set; } = true;
    public int SortOrder { get; set; }
}

// ============================================================
// STEP 5 - Fact Table
// ============================================================
public class FactStep
{
    public bool IsEnabled { get; set; } = true;
    public string TableName { get; set; } = string.Empty;
    public string Schema { get; set; } = "fact";
    public string SourceSchema { get; set; } = "ods";
    public string SourceTable { get; set; } = string.Empty;
    public List<DimensionJoin> DimensionJoins { get; set; } = new();
    public List<FactColumnMapping> Columns { get; set; } = new();
    public bool CreateTableIfNotExists { get; set; } = true;
}

public class DimensionJoin
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DimensionProjectId { get; set; } = string.Empty;
    public string DimensionName { get; set; } = string.Empty;
    public string DimensionSchema { get; set; } = "dim";
    public string SurrogateKeyColumn { get; set; } = string.Empty;
    public List<JoinKeyPair> JoinKeys { get; set; } = new();
    public bool IsRequired { get; set; } = true;
    public int SortOrder { get; set; }
}

public class JoinKeyPair
{
    public string SourceColumn { get; set; } = string.Empty;
    public string DimensionColumn { get; set; } = string.Empty;
}

public class FactColumnMapping
{
    public string SourceColumn { get; set; } = string.Empty;
    public string TargetColumn { get; set; } = string.Empty;
    public DataType DataType { get; set; } = DataType.Decimal;
    public int Size { get; set; }
    public int Precision { get; set; } = 18;
    public int Scale { get; set; } = 2;
    public bool IsNullable { get; set; } = true;
    public ColumnRole Role { get; set; } = ColumnRole.Measure;
    public bool IsSelected { get; set; } = true;
    public int SortOrder { get; set; }
}

// ============================================================
// STEP 6 - Post Processing
// ============================================================
public class PostProcessingStep
{
    public bool IsEnabled { get; set; } = true;
    public bool MoveToOutputOnSuccess { get; set; } = true;
    public bool ArchiveOnSuccess { get; set; } = false;
    public bool DeleteSourceOnSuccess { get; set; } = false;
    public bool RollbackOnError { get; set; } = true;
    public List<PostProcessingAction> CustomActions { get; set; } = new();
    public List<NotificationConfig> Notifications { get; set; } = new();
}

public class PostProcessingAction
{
    public string Name { get; set; } = string.Empty;
    public string Script { get; set; } = string.Empty;
    public TransformationLanguage Language { get; set; } = TransformationLanguage.SQL;
    public bool RunOnSuccess { get; set; } = true;
    public bool RunOnFailure { get; set; } = false;
    public int SortOrder { get; set; }
}

public class NotificationConfig
{
    public string Type { get; set; } = "Email";
    public string Target { get; set; } = string.Empty;
    public bool OnSuccess { get; set; } = false;
    public bool OnFailure { get; set; } = true;
}
