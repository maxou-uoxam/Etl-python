namespace EtlManager.Core.Enums;

public enum Environment
{
    DEV,
    PREPROD,
    RECETTE,
    PROD
}

public enum PipelineStepType
{
    CsvIngestion = 1,
    StagingLoad = 2,
    OdsTransformation = 3,
    DimensionCreation = 4,
    FactTable = 5,
    PostProcessing = 6
}

public enum PipelineStepStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Skipped
}

public enum DimensionLoadMode
{
    Insert,
    Merge
}

public enum TransformationLanguage
{
    Python,
    SQL
}

public enum ColumnRole
{
    SurrogateKey,
    BusinessKey,
    Measure,
    Dimension,
    Attribute,
    AuditField
}

public enum DataType
{
    VarChar,
    NVarChar,
    Int,
    BigInt,
    Decimal,
    Float,
    DateTime,
    Date,
    Bit,
    UniqueIdentifier,
    VarBinary
}

public enum IndexType
{
    Clustered,
    NonClustered,
    Unique,
    ColumnStore
}

public enum ExecutionStatus
{
    NotStarted,
    Running,
    Completed,
    Failed,
    Cancelled
}

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error,
    Critical
}

public enum ProjectStatus
{
    Active,
    Draft,
    Archived
}

public enum CsvDelimiter
{
    Comma,
    Semicolon,
    Tab,
    Pipe,
    Custom
}

public enum FileEncoding
{
    UTF8,
    UTF8BOM,
    Latin1,
    Windows1252,
    ASCII
}
