namespace EtlManager.Core.Models;

/// <summary>
/// Auto-generated documentation model for a project.
/// </summary>
public class ProjectDocumentation
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public ProjectMetrics Metrics { get; set; } = new();
    public DataLineage DataLineage { get; set; } = new();
    public List<DataDictionaryEntry> DataDictionary { get; set; } = new();
    public string MermaidDiagram { get; set; } = string.Empty;
}

public class ProjectMetrics
{
    public int StagingTableCount { get; set; }
    public List<string> StagingTableNames { get; set; } = new();
    public int OdsTableCount { get; set; }
    public List<string> OdsTableNames { get; set; } = new();
    public int DwhTableCount { get; set; }
    public List<string> DwhTableNames { get; set; } = new();
    public int DimensionCount { get; set; }
    public int FactTableCount { get; set; }
    public long? TotalRowsLastRun { get; set; }
    public DateTime? LastSuccessfulRun { get; set; }
}

public class DataLineage
{
    public LineageSource Source { get; set; } = new();
    public LineageStaging Staging { get; set; } = new();
    public LineageOds Ods { get; set; } = new();
    public List<LineageDimension> Dimensions { get; set; } = new();
    public LineageFact? Fact { get; set; }
}

public class LineageSource
{
    public string FileName { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public string FilePattern { get; set; } = string.Empty;
    public string Delimiter { get; set; } = string.Empty;
    public string Encoding { get; set; } = string.Empty;
    public bool HasHeaders { get; set; }
    public int ColumnCount { get; set; }
}

public class LineageStaging
{
    public string TableFullName { get; set; } = string.Empty;
    public List<LineageColumn> Columns { get; set; } = new();
}

public class LineageOds
{
    public string TableFullName { get; set; } = string.Empty;
    public List<OdsLineageColumn> Columns { get; set; } = new();
    public string? FilterExpression { get; set; }
}

public class LineageColumn
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public int? Size { get; set; }
    public bool IsNullable { get; set; }
    public bool IsIndexed { get; set; }
}

public class OdsLineageColumn : LineageColumn
{
    public string? SourceColumn { get; set; }
    public string? TransformationType { get; set; }
    public string? TransformationExpression { get; set; }
    public string? OriginalName { get; set; }
    public bool IsCalculated { get; set; }
}

public class LineageDimension
{
    public string DimensionName { get; set; } = string.Empty;
    public string TableFullName { get; set; } = string.Empty;
    public string LoadMode { get; set; } = string.Empty;
    public List<string> BusinessKeys { get; set; } = new();
    public string SourceTable { get; set; } = string.Empty;
    public List<string> MonitoredColumns { get; set; } = new();
    public List<DimensionLineageColumn> Columns { get; set; } = new();
}

public class DimensionLineageColumn : LineageColumn
{
    public string? Origin { get; set; }
    public string? Role { get; set; }
}

public class LineageFact
{
    public string TableFullName { get; set; } = string.Empty;
    public int JoinCount { get; set; }
    public List<FactJoinSummary> Joins { get; set; } = new();
    public List<FactColumnSummary> Columns { get; set; } = new();
}

public class FactJoinSummary
{
    public string DimensionName { get; set; } = string.Empty;
    public string JoinType { get; set; } = string.Empty;
    public string Keys { get; set; } = string.Empty;
}

public class FactColumnSummary : LineageColumn
{
    public string? Role { get; set; }
    public string? SourceDimension { get; set; }
}

public class DataDictionaryEntry
{
    public string Database { get; set; } = string.Empty;
    public string Schema { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public bool IsIndexed { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsForeignKey { get; set; }
    public string? ForeignKeyReference { get; set; }
    public long? RowCount { get; set; }
    public string? Description { get; set; }
}
