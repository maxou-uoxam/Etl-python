using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using EtlManager.Data.Context;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace EtlManager.Data.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly EtlDbContext _context;
    private static readonly JsonSerializerSettings _jsonSettings = new()
    {
        TypeNameHandling = TypeNameHandling.None,
        NullValueHandling = NullValueHandling.Ignore,
        Formatting = Formatting.None
    };

    public ProjectRepository(EtlDbContext context) => _context = context;

    public async Task<List<EtlProject>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _context.Projects
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);
        return entities.Select(Deserialize).ToList();
    }

    public async Task<EtlProject?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Projects.FindAsync(new object[] { id }, ct);
        return entity is null ? null : Deserialize(entity);
    }

    public async Task<EtlProject> CreateAsync(EtlProject project, CancellationToken ct = default)
    {
        project.CreatedAt = DateTime.UtcNow;
        project.UpdatedAt = DateTime.UtcNow;
        var entity = Serialize(project);
        _context.Projects.Add(entity);
        await _context.SaveChangesAsync(ct);
        return project;
    }

    public async Task<EtlProject> UpdateAsync(EtlProject project, CancellationToken ct = default)
    {
        project.UpdatedAt = DateTime.UtcNow;
        var entity = Serialize(project);
        var existing = await _context.Projects.FindAsync(new object[] { project.Id }, ct)
            ?? throw new KeyNotFoundException($"Project {project.Id} not found");
        _context.Entry(existing).CurrentValues.SetValues(entity);
        existing.ProjectJson = entity.ProjectJson;
        await _context.SaveChangesAsync(ct);
        return project;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Projects.FindAsync(new object[] { id }, ct)
            ?? throw new KeyNotFoundException($"Project {id} not found");
        _context.Projects.Remove(entity);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => await _context.Projects.AnyAsync(p => p.Id == id, ct);

    public async Task<List<EtlProject>> SearchAsync(string searchTerm, CancellationToken ct = default)
    {
        var lower = searchTerm.ToLower();
        var entities = await _context.Projects
            .Where(p => p.Name.ToLower().Contains(lower)
                     || p.Description.ToLower().Contains(lower)
                     || p.SourceProduct.ToLower().Contains(lower))
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);
        return entities.Select(Deserialize).ToList();
    }

    private static ProjectEntity Serialize(EtlProject project) => new()
    {
        Id = project.Id,
        Name = project.Name,
        Description = project.Description,
        Version = project.Version,
        Status = project.Status.ToString(),
        CreatedAt = project.CreatedAt,
        UpdatedAt = project.UpdatedAt,
        CreatedBy = project.CreatedBy,
        SourceProduct = project.SourceProduct,
        Tags = JsonConvert.SerializeObject(project.Tags, _jsonSettings),
        ProjectJson = JsonConvert.SerializeObject(project, _jsonSettings)
    };

    private static EtlProject Deserialize(ProjectEntity entity)
        => JsonConvert.DeserializeObject<EtlProject>(entity.ProjectJson, _jsonSettings)
           ?? throw new InvalidOperationException($"Cannot deserialize project {entity.Id}");
}
