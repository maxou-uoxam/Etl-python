using EtlManager.Core.Enums;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Text;

namespace EtlManager.Business.Services;

/// <summary>
/// Generates well-formatted, commented SQL and Python code for each pipeline step.
/// </summary>
public class CodeGeneratorService : ICodeGeneratorService
{
    public string GenerateStagingCreateTable(StagingStep step, string fullTableName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- Staging Table: {fullTableName}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- All columns are VARCHAR(4000) for raw data ingestion");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine($"IF NOT EXISTS (SELECT 1 FROM sys.tables t");
        sb.AppendLine($"              JOIN sys.schemas s ON s.schema_id = t.schema_id");
        sb.AppendLine($"              WHERE s.name = '{step.Schema}' AND t.name = '{step.TableName}')");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"    CREATE TABLE {fullTableName}");
        sb.AppendLine("    (");
        sb.AppendLine($"        [_ETL_LoadDate]  DATETIME2 NOT NULL DEFAULT GETUTCDATE(),");
        sb.AppendLine($"        [_ETL_FileName]  NVARCHAR(500) NULL,");
        sb.AppendLine($"        [_ETL_RowNumber] INT NOT NULL,");

        var selectedCols = step.Columns.Where(c => c.IsSelected).OrderBy(c => c.SortOrder).ToList();
        foreach (var col in selectedCols)
        {
            sb.AppendLine($"        [{col.TargetColumnName}] {col.DataType} NULL,");
        }

        // Remove last comma
        var content = sb.ToString().TrimEnd();
        if (content.EndsWith(","))
            content = content[..^1];

        sb.Clear();
        sb.AppendLine(content);
        sb.AppendLine("    )");
        sb.AppendLine("END");
        sb.AppendLine("GO");
        sb.AppendLine();

        if (step.TruncateBeforeLoad)
        {
            sb.AppendLine("-- Truncate before load");
            sb.AppendLine($"TRUNCATE TABLE {fullTableName};");
            sb.AppendLine("GO");
        }

        return sb.ToString();
    }

    public string GenerateStagingInsert(StagingStep step, CsvIngestionStep csv)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- ============================================================");
        sb.AppendLine("-- Bulk insert from CSV file");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine("DECLARE @filePath NVARCHAR(500) = N'{SOURCE_FILE}';");
        sb.AppendLine("DECLARE @rowsLoaded INT;");
        sb.AppendLine();
        sb.AppendLine($"BULK INSERT [{step.Schema}].[{step.TableName}]");
        sb.AppendLine("FROM @filePath");
        sb.AppendLine("WITH (");

        var delimiter = csv.Delimiter switch
        {
            CsvDelimiter.Comma => ",",
            CsvDelimiter.Semicolon => ";",
            CsvDelimiter.Tab => "\\t",
            CsvDelimiter.Pipe => "|",
            _ => csv.CustomDelimiter
        };

        sb.AppendLine($"    FIELDTERMINATOR = '{delimiter}',");
        sb.AppendLine("    ROWTERMINATOR  = '\\n',");
        sb.AppendLine(csv.HasHeaders ? "    FIRSTROW       = 2," : "    FIRSTROW       = 1,");
        sb.AppendLine($"    BATCHSIZE      = {step.BatchSize},");
        sb.AppendLine("    TABLOCK,");
        sb.AppendLine("    MAXERRORS      = 0");
        sb.AppendLine(");");
        sb.AppendLine();
        sb.AppendLine("SET @rowsLoaded = @@ROWCOUNT;");
        sb.AppendLine("PRINT CONCAT('Rows loaded to staging: ', @rowsLoaded);");

        return sb.ToString();
    }

    public string GenerateOdsCreateTable(OdsStep step, string fullTableName)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- ODS Table: {fullTableName}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- Typed and transformed data from staging");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine($"IF NOT EXISTS (SELECT 1 FROM sys.tables t");
        sb.AppendLine($"              JOIN sys.schemas s ON s.schema_id = t.schema_id");
        sb.AppendLine($"              WHERE s.name = '{step.Schema}' AND t.name = '{step.TableName}')");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"    CREATE TABLE {fullTableName}");
        sb.AppendLine("    (");

        var cols = step.Columns.Where(c => c.IsSelected).OrderBy(c => c.SortOrder).ToList();
        var lines = new List<string>
        {
            "        [_ETL_LoadDate]   DATETIME2 NOT NULL DEFAULT GETUTCDATE()"
        };

        foreach (var col in cols)
        {
            var typeStr = FormatDataType(col.DetectedType, col.Size, col.Precision, col.Scale);
            var nullable = col.IsNullable ? "NULL" : "NOT NULL";
            lines.Add($"        [{col.TargetColumn}] {typeStr} {nullable}");
        }

        foreach (var calc in step.CalculatedColumns)
        {
            var typeStr = FormatDataType(calc.DataType, calc.Size, 0, 0);
            lines.Add($"        [{calc.Name}] {typeStr} NULL  -- Calculated: {calc.Description}");
        }

        sb.AppendLine(string.Join(",\n", lines));
        sb.AppendLine("    )");
        sb.AppendLine("END");
        sb.AppendLine("GO");
        sb.AppendLine();

        // Indexes
        foreach (var idx in step.Indexes)
        {
            var cols2 = string.Join(", ", idx.Columns.Select(c => $"[{c}]"));
            var unique = idx.IsUnique ? "UNIQUE " : "";
            var idxType = idx.Type == IndexType.Clustered ? "CLUSTERED" : "NONCLUSTERED";
            sb.AppendLine($"CREATE {unique}{idxType} INDEX [{idx.Name}]");
            sb.AppendLine($"    ON {fullTableName} ({cols2});");
            if (idx.IncludedColumns.Any())
            {
                var incCols = string.Join(", ", idx.IncludedColumns.Select(c => $"[{c}]"));
                sb.AppendLine($"    INCLUDE ({incCols})");
            }
            sb.AppendLine("GO");
        }

        return sb.ToString();
    }

    public string GenerateOdsTransformation(OdsStep step, string stagingTable, string odsTable)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- ODS Transformation: {stagingTable} → {odsTable}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine($"INSERT INTO {odsTable}");
        sb.AppendLine("(");

        var cols = step.Columns.Where(c => c.IsSelected).OrderBy(c => c.SortOrder).ToList();
        var targetCols = cols.Select(c => $"    [{c.TargetColumn}]").ToList();
        targetCols.AddRange(step.CalculatedColumns.Select(c => $"    [{c.Name}]"));
        sb.AppendLine(string.Join(",\n", targetCols));
        sb.AppendLine(")");
        sb.AppendLine("SELECT");

        var selectParts = new List<string>();
        foreach (var col in cols)
        {
            var typeStr = FormatDataType(col.DetectedType, col.Size, col.Precision, col.Scale);
            if (!string.IsNullOrWhiteSpace(col.Transformation))
            {
                selectParts.Add($"    -- {col.SourceColumn} → {col.TargetColumn} (transformed)");
                selectParts.Add($"    TRY_CAST({col.Transformation} AS {typeStr}) AS [{col.TargetColumn}]");
            }
            else
            {
                selectParts.Add($"    TRY_CAST([{col.SourceColumn}] AS {typeStr}) AS [{col.TargetColumn}]");
            }
        }

        foreach (var calc in step.CalculatedColumns)
        {
            var typeStr = FormatDataType(calc.DataType, calc.Size, 0, 0);
            selectParts.Add($"    -- Calculated column: {calc.Description}");
            selectParts.Add($"    TRY_CAST(({calc.Expression}) AS {typeStr}) AS [{calc.Name}]");
        }

        sb.AppendLine(string.Join(",\n", selectParts));
        sb.AppendLine($"FROM {stagingTable}");

        if (!string.IsNullOrWhiteSpace(step.FilterExpression))
        {
            sb.AppendLine($"WHERE {step.FilterExpression}");
        }

        sb.AppendLine(";");
        sb.AppendLine("GO");

        return sb.ToString();
    }

    public string GenerateDimensionMerge(DimensionStep dim)
    {
        var sb = new StringBuilder();
        var targetTable = $"[{dim.Schema}].[{dim.DimensionName}]";
        var sourceTable = $"[{dim.SourceSchema}].[{dim.SourceTable}]";

        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- Dimension: {targetTable}");
        sb.AppendLine($"-- Mode: {dim.LoadMode}");
        sb.AppendLine($"-- Source: {sourceTable}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();

        var cols = dim.Columns.Where(c => c.IsSelected).OrderBy(c => c.SortOrder).ToList();

        // CREATE TABLE
        sb.AppendLine($"IF NOT EXISTS (SELECT 1 FROM sys.tables t");
        sb.AppendLine($"              JOIN sys.schemas s ON s.schema_id = t.schema_id");
        sb.AppendLine($"              WHERE s.name = '{dim.Schema}' AND t.name = '{dim.DimensionName}')");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"    CREATE TABLE {targetTable}");
        sb.AppendLine("    (");

        var colLines = new List<string>();
        if (dim.HasSurrogateKey)
            colLines.Add($"        [{dim.SurrogateKeyName}] INT IDENTITY(1,1) NOT NULL PRIMARY KEY CLUSTERED");

        foreach (var col in cols)
        {
            var typeStr = FormatDataType(col.DataType, col.Size, 0, 0);
            var nullable = col.IsNullable ? "NULL" : "NOT NULL";
            colLines.Add($"        [{col.TargetColumn}] {typeStr} {nullable}");
        }
        colLines.Add("        [_ETL_LoadDate]  DATETIME2 NOT NULL DEFAULT GETUTCDATE()");
        colLines.Add("        [_ETL_UpdateDate] DATETIME2 NULL");

        sb.AppendLine(string.Join(",\n", colLines));
        sb.AppendLine("    )");
        sb.AppendLine("END");
        sb.AppendLine("GO");
        sb.AppendLine();

        if (dim.LoadMode == DimensionLoadMode.Insert)
        {
            sb.AppendLine("-- INSERT mode: Add new rows with new surrogate keys");
            sb.AppendLine($"INSERT INTO {targetTable}");
            sb.AppendLine("(");
            sb.AppendLine(string.Join(",\n", cols.Select(c => $"    [{c.TargetColumn}]")));
            sb.AppendLine(")");
            sb.AppendLine("SELECT");
            sb.AppendLine(string.Join(",\n", cols.Select(c => $"    [{c.SourceColumn}]")));
            sb.AppendLine($"FROM {sourceTable} src");
            sb.AppendLine($"WHERE NOT EXISTS (");
            sb.AppendLine($"    SELECT 1 FROM {targetTable} tgt");

            var bkConditions = dim.BusinessKeys.Select(bk => $"    WHERE tgt.[{bk}] = src.[{bk}]");
            sb.AppendLine($"    WHERE {string.Join("\n      AND ", bkConditions)}");
            sb.AppendLine(");");
        }
        else  // MERGE
        {
            sb.AppendLine("-- MERGE mode: Update existing rows + Insert new rows");
            sb.AppendLine($"MERGE INTO {targetTable} AS tgt");
            sb.AppendLine($"USING {sourceTable} AS src");
            sb.AppendLine("ON (");

            var onClauses = dim.BusinessKeys.Select(bk => $"    tgt.[{bk}] = src.[{bk}]");
            sb.AppendLine("    " + string.Join("\n    AND ", onClauses));
            sb.AppendLine(")");

            var monitoredCols = dim.MonitoredColumns.Any() ? dim.MonitoredColumns : cols.Select(c => c.TargetColumn).ToList();

            sb.AppendLine("WHEN MATCHED AND (");
            var updateConditions = monitoredCols.Select(c => $"    ISNULL(tgt.[{c}], '') <> ISNULL(src.[{c}], '')");
            sb.AppendLine("    " + string.Join("\n    OR  ", updateConditions));
            sb.AppendLine(")");
            sb.AppendLine("THEN UPDATE SET");
            var updateSets = cols.Where(c => !dim.BusinessKeys.Contains(c.TargetColumn))
                                 .Select(c => $"    tgt.[{c.TargetColumn}] = src.[{c.SourceColumn}]").ToList();
            updateSets.Add("    tgt.[_ETL_UpdateDate] = GETUTCDATE()");
            sb.AppendLine(string.Join(",\n", updateSets));

            sb.AppendLine("WHEN NOT MATCHED BY TARGET THEN INSERT (");
            sb.AppendLine(string.Join(",\n", cols.Select(c => $"    [{c.TargetColumn}]")));
            sb.AppendLine(")");
            sb.AppendLine("VALUES (");
            sb.AppendLine(string.Join(",\n", cols.Select(c => $"    src.[{c.SourceColumn}]")));
            sb.AppendLine(");");
        }

        sb.AppendLine("GO");
        return sb.ToString();
    }

    public string GenerateFactInsert(FactStep fact)
    {
        var sb = new StringBuilder();
        var targetTable = $"[{fact.Schema}].[{fact.TableName}]";
        var sourceTable = $"[{fact.SourceSchema}].[{fact.SourceTable}]";

        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- Fact Table: {targetTable}");
        sb.AppendLine($"-- Source: {sourceTable}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine($"INSERT INTO {targetTable}");
        sb.AppendLine("(");

        var cols = fact.Columns.Where(c => c.IsSelected).OrderBy(c => c.SortOrder).ToList();
        var allCols = new List<string>();
        allCols.AddRange(fact.DimensionJoins.Select(j => $"    [{j.SurrogateKeyColumn}]"));
        allCols.AddRange(cols.Select(c => $"    [{c.TargetColumn}]"));
        sb.AppendLine(string.Join(",\n", allCols));
        sb.AppendLine(")");
        sb.AppendLine("SELECT");

        var selectParts = new List<string>();
        for (int i = 0; i < fact.DimensionJoins.Count; i++)
        {
            var join = fact.DimensionJoins[i];
            selectParts.Add($"    dim{i + 1}.[{join.SurrogateKeyColumn}]");
        }
        foreach (var col in cols)
        {
            var typeStr = FormatDataType(col.DataType, col.Size, col.Precision, col.Scale);
            selectParts.Add($"    TRY_CAST(src.[{col.SourceColumn}] AS {typeStr}) AS [{col.TargetColumn}]");
        }

        sb.AppendLine(string.Join(",\n", selectParts));
        sb.AppendLine($"FROM {sourceTable} src");

        for (int i = 0; i < fact.DimensionJoins.Count; i++)
        {
            var join = fact.DimensionJoins[i];
            var joinType = join.IsRequired ? "INNER JOIN" : "LEFT JOIN";
            sb.AppendLine($"{joinType} [{join.DimensionSchema}].[{join.DimensionName}] dim{i + 1}");
            var keyConditions = join.JoinKeys.Select(k => $"    dim{i + 1}.[{k.DimensionColumn}] = src.[{k.SourceColumn}]");
            sb.AppendLine($"    ON " + string.Join("\n    AND ", keyConditions));
        }

        sb.AppendLine(";");
        sb.AppendLine("GO");
        return sb.ToString();
    }

    public string GenerateFullPipeline(EtlProject project, Core.Enums.Environment environment)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- ============================================================");
        sb.AppendLine($"-- Full ETL Pipeline: {project.Name}");
        sb.AppendLine($"-- Environment: {environment}");
        sb.AppendLine($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine("-- ============================================================");
        sb.AppendLine();
        sb.AppendLine("BEGIN TRY");
        sb.AppendLine("    BEGIN TRANSACTION;");
        sb.AppendLine();

        if (project.Staging is not null && project.CsvIngestion is not null)
        {
            sb.AppendLine("    -- STEP 2: Load Staging");
            sb.AppendLine($"    -- ... (see transformations/staging/load_staging.sql)");
            sb.AppendLine();
        }

        if (project.OdsTransformation is not null)
        {
            sb.AppendLine("    -- STEP 3: Transform to ODS");
            sb.AppendLine("    -- ... (see transformations/ods/transformations.sql)");
            sb.AppendLine();
        }

        foreach (var dim in project.Dimensions)
        {
            sb.AppendLine($"    -- STEP 4: Load Dimension [{dim.DimensionName}]");
            sb.AppendLine($"    -- ... (see transformations/dwh/dimensions/dim_{dim.DimensionName.ToLower()}.sql)");
            sb.AppendLine();
        }

        if (project.FactTable is not null)
        {
            sb.AppendLine($"    -- STEP 5: Load Fact [{project.FactTable.TableName}]");
            sb.AppendLine($"    -- ... (see transformations/dwh/facts/fact_{project.FactTable.TableName.ToLower()}.sql)");
            sb.AppendLine();
        }

        sb.AppendLine("    COMMIT TRANSACTION;");
        sb.AppendLine("    PRINT 'Pipeline completed successfully.';");
        sb.AppendLine("END TRY");
        sb.AppendLine("BEGIN CATCH");
        sb.AppendLine("    ROLLBACK TRANSACTION;");
        sb.AppendLine("    PRINT CONCAT('Pipeline failed: ', ERROR_MESSAGE());");
        sb.AppendLine("    THROW;");
        sb.AppendLine("END CATCH");
        sb.AppendLine("GO");

        return sb.ToString();
    }

    private static string FormatDataType(DataType type, int size, int precision, int scale) => type switch
    {
        DataType.VarChar => size > 0 ? $"VARCHAR({size})" : "VARCHAR(255)",
        DataType.NVarChar => size > 0 ? $"NVARCHAR({size})" : "NVARCHAR(255)",
        DataType.Int => "INT",
        DataType.BigInt => "BIGINT",
        DataType.Decimal => $"DECIMAL({(precision > 0 ? precision : 18)},{(scale > 0 ? scale : 2)})",
        DataType.Float => "FLOAT",
        DataType.DateTime => "DATETIME2",
        DataType.Date => "DATE",
        DataType.Bit => "BIT",
        DataType.UniqueIdentifier => "UNIQUEIDENTIFIER",
        DataType.VarBinary => size > 0 ? $"VARBINARY({size})" : "VARBINARY(MAX)",
        _ => "NVARCHAR(255)"
    };

    private static string FormatDataType(DataType type, int size, int prec, int scale, bool _)
        => FormatDataType(type, size, prec, scale);
}
