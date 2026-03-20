using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Text;

namespace EtlManager.Business.Services;

public class DocumentationService : IDocumentationService
{
    public Task<ProjectDocumentation> GenerateDocumentationAsync(EtlProject project, CancellationToken ct = default)
    {
        var doc = new ProjectDocumentation
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            GeneratedAt = DateTime.UtcNow,
            Metrics = BuildMetrics(project),
            DataLineage = BuildLineage(project),
            DataDictionary = BuildDataDictionary(project)
        };

        doc.MermaidDiagram = BuildMermaidDiagram(project);

        return Task.FromResult(doc);
    }

    public Task<string> GenerateMermaidDiagramAsync(EtlProject project, CancellationToken ct = default)
        => Task.FromResult(BuildMermaidDiagram(project));

    public Task<string> GenerateDataLineageMarkdownAsync(EtlProject project, CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Data Lineage - {project.Name}");
        sb.AppendLine($"*Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC*");
        sb.AppendLine();

        // Source
        sb.AppendLine("## Source");
        if (project.CsvIngestion is not null)
        {
            sb.AppendLine($"- **File pattern**: `{project.CsvIngestion.FilePattern}`");
            sb.AppendLine($"- **Delimiter**: {project.CsvIngestion.Delimiter}");
            sb.AppendLine($"- **Encoding**: {project.CsvIngestion.Encoding}");
            sb.AppendLine($"- **Has headers**: {project.CsvIngestion.HasHeaders}");
        }
        sb.AppendLine();

        // Staging
        if (project.Staging is not null)
        {
            sb.AppendLine("## Staging");
            sb.AppendLine($"- **Table**: `[{project.Staging.Schema}].[{project.Staging.TableName}]`");
            sb.AppendLine($"- **Truncate before load**: {project.Staging.TruncateBeforeLoad}");
            sb.AppendLine();
            sb.AppendLine("| Column | Type | Nullable |");
            sb.AppendLine("|--------|------|----------|");
            foreach (var col in project.Staging.Columns.Where(c => c.IsSelected))
                sb.AppendLine($"| {col.TargetColumnName} | {col.DataType} | Yes |");
            sb.AppendLine();
        }

        // ODS
        if (project.OdsTransformation is not null)
        {
            sb.AppendLine("## ODS (Operational Data Store)");
            sb.AppendLine($"- **Table**: `[{project.OdsTransformation.Schema}].[{project.OdsTransformation.TableName}]`");
            if (!string.IsNullOrWhiteSpace(project.OdsTransformation.FilterExpression))
                sb.AppendLine($"- **Filter**: `{project.OdsTransformation.FilterExpression}`");
            sb.AppendLine();
            sb.AppendLine("| Column | Type | Source | Transformation | Nullable |");
            sb.AppendLine("|--------|------|--------|----------------|----------|");
            foreach (var col in project.OdsTransformation.Columns.Where(c => c.IsSelected))
            {
                var src = string.IsNullOrWhiteSpace(col.OriginalName) ? col.SourceColumn : $"{col.SourceColumn} *(was {col.OriginalName})*";
                var transform = string.IsNullOrWhiteSpace(col.Transformation) ? "-" : $"`{col.Transformation}`";
                sb.AppendLine($"| {col.TargetColumn} | {col.DetectedType}({col.Size}) | {src} | {transform} | {(col.IsNullable ? "Yes" : "No")} |");
            }
            foreach (var calc in project.OdsTransformation.CalculatedColumns)
                sb.AppendLine($"| {calc.Name} | {calc.DataType}({calc.Size}) | *Calculated* | `{calc.Expression}` | Yes |");
            sb.AppendLine();
        }

        // Dimensions
        foreach (var dim in project.Dimensions)
        {
            sb.AppendLine($"## Dimension: {dim.DimensionName}");
            sb.AppendLine($"- **Table**: `[{dim.Schema}].[{dim.DimensionName}]`");
            sb.AppendLine($"- **Load mode**: {dim.LoadMode}");
            sb.AppendLine($"- **Source**: `[{dim.SourceSchema}].[{dim.SourceTable}]`");
            if (dim.BusinessKeys.Any())
                sb.AppendLine($"- **Business keys**: {string.Join(", ", dim.BusinessKeys.Select(k => $"`{k}`"))}");
            if (dim.MonitoredColumns.Any())
                sb.AppendLine($"- **Monitored columns**: {string.Join(", ", dim.MonitoredColumns.Select(c => $"`{c}`"))}");
            sb.AppendLine();
            sb.AppendLine("| Column | Type | Role | Nullable |");
            sb.AppendLine("|--------|------|------|----------|");
            foreach (var col in dim.Columns.Where(c => c.IsSelected))
                sb.AppendLine($"| {col.TargetColumn} | {col.DataType}({col.Size}) | {col.Role} | {(col.IsNullable ? "Yes" : "No")} |");
            sb.AppendLine();
        }

        // Fact Table
        if (project.FactTable is not null)
        {
            sb.AppendLine($"## Fact Table: {project.FactTable.TableName}");
            sb.AppendLine($"- **Table**: `[{project.FactTable.Schema}].[{project.FactTable.TableName}]`");
            sb.AppendLine($"- **Number of joins**: {project.FactTable.DimensionJoins.Count}");
            sb.AppendLine();
            sb.AppendLine("### Dimension Joins");
            sb.AppendLine("| Dimension | Type | Join Keys |");
            sb.AppendLine("|-----------|------|-----------|");
            foreach (var j in project.FactTable.DimensionJoins)
            {
                var keys = string.Join(", ", j.JoinKeys.Select(k => $"{k.SourceColumn}={k.DimensionColumn}"));
                sb.AppendLine($"| {j.DimensionName} | {(j.IsRequired ? "INNER" : "LEFT")} | {keys} |");
            }
            sb.AppendLine();
            sb.AppendLine("### Columns");
            sb.AppendLine("| Column | Type | Role | Nullable |");
            sb.AppendLine("|--------|------|------|----------|");
            foreach (var col in project.FactTable.Columns.Where(c => c.IsSelected))
                sb.AppendLine($"| {col.TargetColumn} | {col.DataType}({col.Size}) | {col.Role} | {(col.IsNullable ? "Yes" : "No")} |");
        }

        return Task.FromResult(sb.ToString());
    }

    public Task ExportToExcelAsync(List<DataDictionaryEntry> entries, string outputPath, CancellationToken ct = default)
    {
        // CSV fallback (Excel export would require ClosedXML or EPPlus package)
        var sb = new StringBuilder();
        sb.AppendLine("Database,Schema,Table,Column,Type,Nullable,IsIndexed,IsPrimaryKey,RowCount,Description");
        foreach (var e in entries)
        {
            sb.AppendLine($"{e.Database},{e.Schema},{e.TableName},{e.ColumnName},{e.DataType}," +
                          $"{e.IsNullable},{e.IsIndexed},{e.IsPrimaryKey},{e.RowCount},{e.Description}");
        }
        return File.WriteAllTextAsync(outputPath, sb.ToString(), ct);
    }

    private static ProjectMetrics BuildMetrics(EtlProject project)
    {
        var metrics = new ProjectMetrics();

        if (project.Staging is not null)
        {
            metrics.StagingTableCount = 1;
            metrics.StagingTableNames.Add($"[{project.Staging.Schema}].[{project.Staging.TableName}]");
        }

        if (project.OdsTransformation is not null)
        {
            metrics.OdsTableCount = 1;
            metrics.OdsTableNames.Add($"[{project.OdsTransformation.Schema}].[{project.OdsTransformation.TableName}]");
        }

        metrics.DimensionCount = project.Dimensions.Count;
        foreach (var dim in project.Dimensions)
        {
            metrics.DwhTableNames.Add($"[{dim.Schema}].[{dim.DimensionName}]");
            metrics.DwhTableCount++;
        }

        if (project.FactTable is not null)
        {
            metrics.FactTableCount = 1;
            metrics.DwhTableNames.Add($"[{project.FactTable.Schema}].[{project.FactTable.TableName}]");
            metrics.DwhTableCount++;
        }

        return metrics;
    }

    private static DataLineage BuildLineage(EtlProject project)
    {
        var lineage = new DataLineage();

        if (project.CsvIngestion is not null)
        {
            lineage.Source = new LineageSource
            {
                FilePattern = project.CsvIngestion.FilePattern,
                Delimiter = project.CsvIngestion.Delimiter.ToString(),
                Encoding = project.CsvIngestion.Encoding.ToString(),
                HasHeaders = project.CsvIngestion.HasHeaders,
                ColumnCount = project.CsvIngestion.DetectedColumns.Count
            };
        }

        if (project.Staging is not null)
        {
            lineage.Staging = new LineageStaging
            {
                TableFullName = $"[{project.Staging.Schema}].[{project.Staging.TableName}]",
                Columns = project.Staging.Columns.Where(c => c.IsSelected)
                    .Select(c => new LineageColumn
                    {
                        Name = c.TargetColumnName,
                        DataType = c.DataType,
                        IsNullable = true
                    }).ToList()
            };
        }

        if (project.OdsTransformation is not null)
        {
            lineage.Ods = new LineageOds
            {
                TableFullName = $"[{project.OdsTransformation.Schema}].[{project.OdsTransformation.TableName}]",
                FilterExpression = project.OdsTransformation.FilterExpression,
                Columns = project.OdsTransformation.Columns.Where(c => c.IsSelected)
                    .Select(c => new OdsLineageColumn
                    {
                        Name = c.TargetColumn,
                        DataType = c.DetectedType.ToString(),
                        Size = c.Size,
                        IsNullable = c.IsNullable,
                        SourceColumn = c.SourceColumn,
                        TransformationExpression = c.Transformation,
                        OriginalName = c.OriginalName,
                        IsCalculated = c.IsCalculated
                    }).ToList()
            };
        }

        foreach (var dim in project.Dimensions)
        {
            lineage.Dimensions.Add(new LineageDimension
            {
                DimensionName = dim.DimensionName,
                TableFullName = $"[{dim.Schema}].[{dim.DimensionName}]",
                LoadMode = dim.LoadMode.ToString(),
                BusinessKeys = dim.BusinessKeys,
                SourceTable = $"[{dim.SourceSchema}].[{dim.SourceTable}]",
                MonitoredColumns = dim.MonitoredColumns,
                Columns = dim.Columns.Where(c => c.IsSelected).Select(c => new DimensionLineageColumn
                {
                    Name = c.TargetColumn,
                    DataType = c.DataType.ToString(),
                    Size = c.Size,
                    IsNullable = c.IsNullable,
                    Role = c.Role.ToString()
                }).ToList()
            });
        }

        if (project.FactTable is not null)
        {
            lineage.Fact = new LineageFact
            {
                TableFullName = $"[{project.FactTable.Schema}].[{project.FactTable.TableName}]",
                JoinCount = project.FactTable.DimensionJoins.Count,
                Joins = project.FactTable.DimensionJoins.Select(j => new FactJoinSummary
                {
                    DimensionName = j.DimensionName,
                    JoinType = j.IsRequired ? "INNER" : "LEFT",
                    Keys = string.Join(", ", j.JoinKeys.Select(k => $"{k.SourceColumn}={k.DimensionColumn}"))
                }).ToList(),
                Columns = project.FactTable.Columns.Where(c => c.IsSelected).Select(c => new FactColumnSummary
                {
                    Name = c.TargetColumn,
                    DataType = c.DataType.ToString(),
                    Size = c.Size,
                    IsNullable = c.IsNullable,
                    Role = c.Role.ToString()
                }).ToList()
            };
        }

        return lineage;
    }

    private static List<DataDictionaryEntry> BuildDataDictionary(EtlProject project)
    {
        var entries = new List<DataDictionaryEntry>();
        const string db = "DataWarehouse";

        if (project.Staging is not null)
        {
            foreach (var col in project.Staging.Columns.Where(c => c.IsSelected))
                entries.Add(new DataDictionaryEntry
                {
                    Database = db, Schema = project.Staging.Schema,
                    TableName = project.Staging.TableName, ColumnName = col.TargetColumnName,
                    DataType = col.DataType, IsNullable = true
                });
        }

        if (project.OdsTransformation is not null)
        {
            foreach (var col in project.OdsTransformation.Columns.Where(c => c.IsSelected))
                entries.Add(new DataDictionaryEntry
                {
                    Database = db, Schema = project.OdsTransformation.Schema,
                    TableName = project.OdsTransformation.TableName, ColumnName = col.TargetColumn,
                    DataType = $"{col.DetectedType}({col.Size})", IsNullable = col.IsNullable
                });
        }

        foreach (var dim in project.Dimensions)
        {
            foreach (var col in dim.Columns.Where(c => c.IsSelected))
                entries.Add(new DataDictionaryEntry
                {
                    Database = db, Schema = dim.Schema,
                    TableName = dim.DimensionName, ColumnName = col.TargetColumn,
                    DataType = $"{col.DataType}({col.Size})", IsNullable = col.IsNullable,
                    IsPrimaryKey = col.Role == Core.Enums.ColumnRole.SurrogateKey
                });
        }

        if (project.FactTable is not null)
        {
            foreach (var col in project.FactTable.Columns.Where(c => c.IsSelected))
                entries.Add(new DataDictionaryEntry
                {
                    Database = db, Schema = project.FactTable.Schema,
                    TableName = project.FactTable.TableName, ColumnName = col.TargetColumn,
                    DataType = $"{col.DataType}({col.Size})", IsNullable = col.IsNullable
                });
        }

        return entries;
    }

    private static string BuildMermaidDiagram(EtlProject project)
    {
        var sb = new StringBuilder();
        sb.AppendLine("erDiagram");
        sb.AppendLine();

        if (project.Staging is not null)
        {
            sb.AppendLine($"    {project.Staging.TableName.ToUpper()} {{");
            foreach (var col in project.Staging.Columns.Where(c => c.IsSelected).Take(8))
                sb.AppendLine($"        varchar {col.TargetColumnName}");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        if (project.OdsTransformation is not null)
        {
            sb.AppendLine($"    {project.OdsTransformation.TableName.ToUpper()} {{");
            foreach (var col in project.OdsTransformation.Columns.Where(c => c.IsSelected).Take(10))
                sb.AppendLine($"        {col.DetectedType.ToString().ToLower()} {col.TargetColumn}");
            sb.AppendLine("    }");

            if (project.Staging is not null)
                sb.AppendLine($"    {project.Staging.TableName.ToUpper()} ||--o{{ {project.OdsTransformation.TableName.ToUpper()} : \"transformed to\"");
            sb.AppendLine();
        }

        foreach (var dim in project.Dimensions)
        {
            sb.AppendLine($"    DIM_{dim.DimensionName.ToUpper()} {{");
            if (dim.HasSurrogateKey)
                sb.AppendLine($"        int {dim.SurrogateKeyName} PK");
            foreach (var col in dim.Columns.Where(c => c.IsSelected).Take(8))
                sb.AppendLine($"        {col.DataType.ToString().ToLower()} {col.TargetColumn}");
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        if (project.FactTable is not null)
        {
            sb.AppendLine($"    FACT_{project.FactTable.TableName.ToUpper()} {{");
            foreach (var join in project.FactTable.DimensionJoins)
                sb.AppendLine($"        int {join.SurrogateKeyColumn} FK");
            foreach (var col in project.FactTable.Columns.Where(c => c.IsSelected).Take(8))
                sb.AppendLine($"        {col.DataType.ToString().ToLower()} {col.TargetColumn}");
            sb.AppendLine("    }");
            sb.AppendLine();

            foreach (var join in project.FactTable.DimensionJoins)
            {
                var rel = join.IsRequired ? "||" : "|o";
                sb.AppendLine($"    DIM_{join.DimensionName.ToUpper()} {rel}--o{{ FACT_{project.FactTable.TableName.ToUpper()} : \"\"");
            }
        }

        return sb.ToString();
    }
}
