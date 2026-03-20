using CsvHelper;
using CsvHelper.Configuration;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Globalization;
using System.Text;

namespace EtlManager.Business.Services;

/// <summary>
/// Analyses CSV files: detects format, column types, and provides pagination preview.
/// </summary>
public class CsvAnalysisService : ICsvAnalysisService
{
    private static readonly string[] DateFormats = { "dd/MM/yyyy", "yyyy-MM-dd", "MM/dd/yyyy", "dd-MM-yyyy", "yyyyMMdd" };

    public async Task<CsvAnalysisResult> AnalyzeAsync(string filePath, CsvIngestionStep config,
        CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
            return new CsvAnalysisResult { Success = false };

        var result = new CsvAnalysisResult { Success = true, HasHeaders = config.HasHeaders };
        var encoding = GetEncoding(config.Encoding);
        var delimiter = GetDelimiter(config);

        var columnStats = new Dictionary<string, ColumnStat>();
        long rowCount = 0;

        using var reader = new StreamReader(filePath, encoding);
        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter,
            HasHeaderRecord = config.HasHeaders,
            BadDataFound = null,
            MissingFieldFound = null
        };

        using var csv = new CsvReader(reader, csvConfig);

        if (config.HasHeaders)
            await csv.ReadAsync();
        csv.ReadHeader();
        var headers = csv.HeaderRecord ?? Array.Empty<string>();

        foreach (var h in headers)
            columnStats[h] = new ColumnStat { Name = h };

        while (await csv.ReadAsync())
        {
            ct.ThrowIfCancellationRequested();
            rowCount++;

            foreach (var h in headers)
            {
                var val = csv.GetField(h) ?? string.Empty;
                var stat = columnStats[h];
                stat.TotalRows++;
                if (string.IsNullOrWhiteSpace(val)) { stat.NullCount++; continue; }
                stat.MaxLength = Math.Max(stat.MaxLength, val.Length);
                if (rowCount <= 3) stat.Samples.Add(val);
                AnalyzeValue(stat, val);
            }

            if (rowCount <= 20)
                result.SampleRows.Add(headers.Select(h => csv.GetField(h) ?? "").ToArray());
        }

        result.RowCount = rowCount;
        result.DetectedDelimiter = delimiter;
        result.DetectedEncoding = encoding.EncodingName;

        var idx = 0;
        foreach (var (name, stat) in columnStats)
        {
            result.Columns.Add(new CsvColumnDefinition
            {
                Index = idx++,
                Name = name,
                DetectedType = InferType(stat),
                MaxLength = (int)(stat.MaxLength * 1.3) + 10,  // +30% buffer
                IsNullable = stat.NullCount > 0,
                SampleValue = stat.Samples.FirstOrDefault()
            });
        }

        return result;
    }

    public async Task<List<string[]>> GetPreviewAsync(string filePath, CsvIngestionStep config,
        int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var result = new List<string[]>();
        var encoding = GetEncoding(config.Encoding);
        var delimiter = GetDelimiter(config);

        using var reader = new StreamReader(filePath, encoding);
        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter,
            HasHeaderRecord = config.HasHeaders,
            BadDataFound = null
        };

        using var csv = new CsvReader(reader, csvConfig);
        if (config.HasHeaders)
        {
            await csv.ReadAsync();
            csv.ReadHeader();
        }

        var skip = pageNumber * pageSize;
        long current = 0;
        while (await csv.ReadAsync())
        {
            ct.ThrowIfCancellationRequested();
            if (current < skip) { current++; continue; }
            if (result.Count >= pageSize) break;
            result.Add(csv.HeaderRecord!.Select(h => csv.GetField(h) ?? "").ToArray());
            current++;
        }

        return result;
    }

    public async Task<long> CountRowsAsync(string filePath, CancellationToken ct = default)
    {
        long count = 0;
        using var reader = new StreamReader(filePath);
        while (await reader.ReadLineAsync(ct) is not null)
            count++;
        return count - 1; // subtract header
    }

    private static void AnalyzeValue(ColumnStat stat, string value)
    {
        if (int.TryParse(value, out _)) { stat.IntCount++; return; }
        if (long.TryParse(value, out _)) { stat.LongCount++; return; }
        if (decimal.TryParse(value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out _))
        { stat.DecimalCount++; return; }
        foreach (var fmt in DateFormats)
            if (DateTime.TryParseExact(value, fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            { stat.DateCount++; return; }
        if (value.ToLower() is "true" or "false" or "0" or "1") stat.BoolCount++;
    }

    private static string InferType(ColumnStat stat)
    {
        var data = stat.TotalRows - stat.NullCount;
        if (data == 0) return "string";
        if (stat.DateCount == data) return "datetime";
        if (stat.BoolCount == data) return "bool";
        if (stat.IntCount == data) return "int";
        if (stat.LongCount == data) return "long";
        if ((stat.DecimalCount + stat.IntCount) == data) return "decimal";
        return "string";
    }

    private static string GetDelimiter(CsvIngestionStep config) => config.Delimiter switch
    {
        Core.Enums.CsvDelimiter.Comma => ",",
        Core.Enums.CsvDelimiter.Semicolon => ";",
        Core.Enums.CsvDelimiter.Tab => "\t",
        Core.Enums.CsvDelimiter.Pipe => "|",
        Core.Enums.CsvDelimiter.Custom => config.CustomDelimiter,
        _ => ";"
    };

    private static Encoding GetEncoding(Core.Enums.FileEncoding enc) => enc switch
    {
        Core.Enums.FileEncoding.UTF8 => new UTF8Encoding(false),
        Core.Enums.FileEncoding.UTF8BOM => new UTF8Encoding(true),
        Core.Enums.FileEncoding.Latin1 => Encoding.Latin1,
        Core.Enums.FileEncoding.Windows1252 => CodePagesEncodingProvider.Instance.GetEncoding(1252) ?? Encoding.Latin1,
        Core.Enums.FileEncoding.ASCII => Encoding.ASCII,
        _ => Encoding.UTF8
    };

    private class ColumnStat
    {
        public string Name { get; set; } = string.Empty;
        public int TotalRows { get; set; }
        public int NullCount { get; set; }
        public int MaxLength { get; set; }
        public int IntCount { get; set; }
        public int LongCount { get; set; }
        public int DecimalCount { get; set; }
        public int DateCount { get; set; }
        public int BoolCount { get; set; }
        public List<string> Samples { get; } = new();
    }
}
