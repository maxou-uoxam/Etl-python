using EtlManager.Core.Enums;

namespace EtlManager.Core.Models;

/// <summary>
/// Represents an ETL project that replaces an SSIS package.
/// Stored in SQLite locally and serialized to YAML for Git versioning.
/// </summary>
public class EtlProject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public string SourceProduct { get; set; } = string.Empty;

    // File system paths (relative, with {env} placeholder)
    public string SourceFolderTemplate { get; set; } = "{env}/{product}/Entrée";
    public string OutputFolderTemplate { get; set; } = "{env}/{product}/Sortie";
    public string ArchiveFolderTemplate { get; set; } = "{env}/{product}/Archive";

    // Environment configurations
    public List<EnvironmentConfig> Environments { get; set; } = new();

    // Pipeline steps
    public CsvIngestionStep? CsvIngestion { get; set; }
    public StagingStep? Staging { get; set; }
    public OdsStep? OdsTransformation { get; set; }
    public List<DimensionStep> Dimensions { get; set; } = new();
    public FactStep? FactTable { get; set; }
    public PostProcessingStep? PostProcessing { get; set; }

    // Tags for organization
    public List<string> Tags { get; set; } = new();

    // Git metadata
    public string? GitRepository { get; set; }
    public string? LastCommitHash { get; set; }
}

public class EnvironmentConfig
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Enums.Environment EnvironmentType { get; set; }
    public string RootPath { get; set; } = string.Empty;
    public SqlServerConnection SqlServerConnection { get; set; } = new();
    public bool IsActive { get; set; } = true;
}

public class SqlServerConnection
{
    public string Server { get; set; } = string.Empty;
    public string Database { get; set; } = string.Empty;
    public bool UseWindowsAuth { get; set; } = true;
    public string? Username { get; set; }

    // Password stored encrypted
    public string? EncryptedPassword { get; set; }

    public string StagingSchema { get; set; } = "sta";
    public string OdsSchema { get; set; } = "ods";
    public string DwhSchema { get; set; } = "dim";
    public string FactSchema { get; set; } = "fact";

    public int CommandTimeoutSeconds { get; set; } = 300;
    public int ConnectionTimeoutSeconds { get; set; } = 30;

    public string BuildConnectionString()
    {
        var auth = UseWindowsAuth
            ? "Integrated Security=True;TrustServerCertificate=True"
            : $"User Id={Username};Password=<decrypted>;TrustServerCertificate=True";
        return $"Server={Server};Database={Database};{auth}";
    }
}
