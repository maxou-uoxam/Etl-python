using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace EtlManager.Business.Services;

public class ConnectionService : IConnectionService
{
    private readonly IEncryptionService _encryption;
    private readonly ILogger<ConnectionService> _logger;

    public ConnectionService(IEncryptionService encryption, ILogger<ConnectionService> logger)
    {
        _encryption = encryption;
        _logger = logger;
    }

    public async Task<bool> TestConnectionAsync(SqlServerConnection connection, CancellationToken ct = default)
    {
        try
        {
            var cs = BuildConnectionString(connection);
            await using var conn = new SqlConnection(cs);
            await conn.OpenAsync(ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Connection test failed: {Message}", ex.Message);
            return false;
        }
    }

    public async Task<List<string>> GetTablesAsync(SqlServerConnection connection, string schema, CancellationToken ct = default)
    {
        var tables = new List<string>();
        var cs = BuildConnectionString(connection);
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync(ct);
        var cmd = new SqlCommand(
            "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = @schema ORDER BY TABLE_NAME",
            conn);
        cmd.Parameters.AddWithValue("@schema", schema);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            tables.Add(reader.GetString(0));
        return tables;
    }

    public async Task<List<string>> GetColumnsAsync(SqlServerConnection connection, string schema, string tableName, CancellationToken ct = default)
    {
        var columns = new List<string>();
        var cs = BuildConnectionString(connection);
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync(ct);
        var cmd = new SqlCommand(
            "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table ORDER BY ORDINAL_POSITION",
            conn);
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table", tableName);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            columns.Add(reader.GetString(0));
        return columns;
    }

    public async Task<DataDictionaryEntry[]> GetDataDictionaryAsync(SqlServerConnection connection, string schema, string tableName, CancellationToken ct = default)
    {
        var entries = new List<DataDictionaryEntry>();
        var cs = BuildConnectionString(connection);
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync(ct);

        const string sql = @"
            SELECT
                c.COLUMN_NAME,
                c.DATA_TYPE,
                c.CHARACTER_MAXIMUM_LENGTH,
                c.NUMERIC_PRECISION,
                c.NUMERIC_SCALE,
                c.IS_NULLABLE,
                CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_PK,
                CASE WHEN idx.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_INDEXED
            FROM INFORMATION_SCHEMA.COLUMNS c
            LEFT JOIN (
                SELECT ku.COLUMN_NAME
                FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku
                    ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                    AND tc.TABLE_SCHEMA = @schema AND tc.TABLE_NAME = @table
            ) pk ON pk.COLUMN_NAME = c.COLUMN_NAME
            LEFT JOIN (
                SELECT DISTINCT col.name AS COLUMN_NAME
                FROM sys.indexes i
                JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                JOIN sys.columns col ON ic.object_id = col.object_id AND ic.column_id = col.column_id
                JOIN sys.tables t ON i.object_id = t.object_id
                JOIN sys.schemas s ON t.schema_id = s.schema_id
                WHERE s.name = @schema AND t.name = @table
            ) idx ON idx.COLUMN_NAME = c.COLUMN_NAME
            WHERE c.TABLE_SCHEMA = @schema AND c.TABLE_NAME = @table
            ORDER BY c.ORDINAL_POSITION";

        var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@schema", schema);
        cmd.Parameters.AddWithValue("@table", tableName);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var dataType = reader.GetString(1);
            var maxLen = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2);
            var fullType = maxLen.HasValue ? $"{dataType}({maxLen})" : dataType;

            entries.Add(new DataDictionaryEntry
            {
                Schema = schema,
                TableName = tableName,
                ColumnName = reader.GetString(0),
                DataType = fullType,
                IsNullable = reader.GetString(5) == "YES",
                IsPrimaryKey = reader.GetInt32(6) == 1,
                IsIndexed = reader.GetInt32(7) == 1
            });
        }

        return entries.ToArray();
    }

    private string BuildConnectionString(SqlServerConnection connection)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = connection.Server,
            InitialCatalog = connection.Database,
            ConnectTimeout = connection.ConnectionTimeoutSeconds,
            CommandTimeout = connection.CommandTimeoutSeconds,
            TrustServerCertificate = true
        };

        if (connection.UseWindowsAuth)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.UserID = connection.Username;
            builder.Password = _encryption.Decrypt(connection.EncryptedPassword ?? "");
        }

        return builder.ConnectionString;
    }
}
