using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace EtlManager.Business.Services;

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _repository;
    private readonly IYamlSerializationService _yaml;
    private readonly ICodeGeneratorService _codeGen;
    private readonly ILogger<ProjectService> _logger;

    public ProjectService(
        IProjectRepository repository,
        IYamlSerializationService yaml,
        ICodeGeneratorService codeGen,
        ILogger<ProjectService> logger)
    {
        _repository = repository;
        _yaml = yaml;
        _codeGen = codeGen;
        _logger = logger;
    }

    public Task<List<EtlProject>> GetAllProjectsAsync(CancellationToken ct = default)
        => _repository.GetAllAsync(ct);

    public Task<EtlProject?> GetProjectAsync(Guid id, CancellationToken ct = default)
        => _repository.GetByIdAsync(id, ct);

    public async Task<EtlProject> CreateProjectAsync(EtlProject project, CancellationToken ct = default)
    {
        var errors = await ValidateProjectAsync(project, ct);
        if (errors.Any(e => e.Severity == "Error"))
            throw new InvalidOperationException($"Project validation failed: {errors.First(e => e.Severity == "Error").Message}");

        _logger.LogInformation("Creating project {Name}", project.Name);
        return await _repository.CreateAsync(project, ct);
    }

    public async Task<EtlProject> UpdateProjectAsync(EtlProject project, CancellationToken ct = default)
    {
        var errors = await ValidateProjectAsync(project, ct);
        if (errors.Any(e => e.Severity == "Error"))
            throw new InvalidOperationException($"Project validation failed: {errors.First(e => e.Severity == "Error").Message}");

        _logger.LogInformation("Updating project {Id} ({Name})", project.Id, project.Name);
        return await _repository.UpdateAsync(project, ct);
    }

    public async Task DeleteProjectAsync(Guid id, CancellationToken ct = default)
    {
        _logger.LogInformation("Deleting project {Id}", id);
        await _repository.DeleteAsync(id, ct);
    }

    public Task<string> ExportToYamlAsync(Guid projectId, CancellationToken ct = default)
        => _repository.GetByIdAsync(projectId, ct)
            .ContinueWith(t =>
            {
                var project = t.Result ?? throw new KeyNotFoundException($"Project {projectId} not found");
                return _yaml.Serialize(project);
            }, ct);

    public Task<EtlProject> ImportFromYamlAsync(string yaml, CancellationToken ct = default)
    {
        var project = _yaml.Deserialize<EtlProject>(yaml);
        project.Id = Guid.NewGuid();  // New ID on import
        return _repository.CreateAsync(project, ct);
    }

    /// <summary>
    /// Saves the project as a Git-friendly folder structure with SQL/Python/YAML files.
    /// </summary>
    public async Task SaveProjectFilesAsync(EtlProject project, string outputPath, CancellationToken ct = default)
    {
        var projectDir = Path.Combine(outputPath, project.Name.Replace(" ", "-").ToLower());
        Directory.CreateDirectory(projectDir);

        // project.yaml
        var yaml = _yaml.Serialize(project);
        await File.WriteAllTextAsync(Path.Combine(projectDir, "project.yaml"), yaml, ct);

        // transformations/staging/
        var stagingDir = Path.Combine(projectDir, "transformations", "staging");
        Directory.CreateDirectory(stagingDir);
        if (project.Staging is not null && project.CsvIngestion is not null)
        {
            var sql = _codeGen.GenerateStagingCreateTable(project.Staging,
                $"[{project.Staging.Schema}].[{project.Staging.TableName}]");
            await File.WriteAllTextAsync(Path.Combine(stagingDir, "load_staging.sql"), sql, ct);
        }

        // transformations/ods/
        var odsDir = Path.Combine(projectDir, "transformations", "ods");
        Directory.CreateDirectory(odsDir);
        if (project.OdsTransformation is not null && project.Staging is not null)
        {
            var odsSql = _codeGen.GenerateOdsTransformation(project.OdsTransformation,
                $"[{project.Staging.Schema}].[{project.Staging.TableName}]",
                $"[{project.OdsTransformation.Schema}].[{project.OdsTransformation.TableName}]");
            await File.WriteAllTextAsync(Path.Combine(odsDir, "transformations.sql"), odsSql, ct);
        }

        // transformations/dwh/dimensions/
        var dimDir = Path.Combine(projectDir, "transformations", "dwh", "dimensions");
        Directory.CreateDirectory(dimDir);
        foreach (var dim in project.Dimensions)
        {
            var sql = _codeGen.GenerateDimensionMerge(dim);
            await File.WriteAllTextAsync(Path.Combine(dimDir, $"dim_{dim.DimensionName.ToLower()}.sql"), sql, ct);
        }

        // transformations/dwh/facts/
        if (project.FactTable is not null)
        {
            var factDir = Path.Combine(projectDir, "transformations", "dwh", "facts");
            Directory.CreateDirectory(factDir);
            var sql = _codeGen.GenerateFactInsert(project.FactTable);
            await File.WriteAllTextAsync(Path.Combine(factDir, $"fact_{project.FactTable.TableName.ToLower()}.sql"), sql, ct);
        }

        // schemas/
        var schemasDir = Path.Combine(projectDir, "schemas");
        Directory.CreateDirectory(schemasDir);

        // documentation/
        var docsDir = Path.Combine(projectDir, "documentation");
        Directory.CreateDirectory(docsDir);

        _logger.LogInformation("Project files saved to {Path}", projectDir);
    }

    public Task<List<ValidationResult>> ValidateProjectAsync(EtlProject project, CancellationToken ct = default)
    {
        var results = new List<ValidationResult>();

        if (string.IsNullOrWhiteSpace(project.Name))
            results.Add(new ValidationResult { PropertyName = "Name", Message = "Project name is required.", Severity = "Error" });

        if (project.Name?.Length > 100)
            results.Add(new ValidationResult { PropertyName = "Name", Message = "Project name cannot exceed 100 characters.", Severity = "Error" });

        if (!project.Environments.Any())
            results.Add(new ValidationResult { PropertyName = "Environments", Message = "At least one environment must be configured.", Severity = "Warning" });

        foreach (var env in project.Environments)
        {
            if (string.IsNullOrWhiteSpace(env.SqlServerConnection.Server))
                results.Add(new ValidationResult
                {
                    PropertyName = $"Environments[{env.EnvironmentType}].Server",
                    Message = $"SQL Server connection for {env.EnvironmentType} must have a server name.",
                    Severity = "Error"
                });
        }

        if (project.Staging is not null && string.IsNullOrWhiteSpace(project.Staging.TableName))
            results.Add(new ValidationResult { PropertyName = "Staging.TableName", Message = "Staging table name is required.", Severity = "Error" });

        foreach (var dim in project.Dimensions)
        {
            if (dim.LoadMode == Core.Enums.DimensionLoadMode.Merge && !dim.BusinessKeys.Any())
                results.Add(new ValidationResult
                {
                    PropertyName = $"Dimensions[{dim.DimensionName}].BusinessKeys",
                    Message = $"Dimension '{dim.DimensionName}' in MERGE mode requires at least one business key.",
                    Severity = "Error"
                });
        }

        return Task.FromResult(results);
    }
}
