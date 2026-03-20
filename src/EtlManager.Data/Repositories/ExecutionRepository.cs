using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using EtlManager.Data.Context;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace EtlManager.Data.Repositories;

public class ExecutionRepository : IExecutionRepository
{
    private readonly EtlDbContext _context;
    private static readonly JsonSerializerSettings _jsonSettings = new()
    {
        NullValueHandling = NullValueHandling.Ignore
    };

    public ExecutionRepository(EtlDbContext context) => _context = context;

    public async Task<List<ExecutionRun>> GetByProjectAsync(Guid projectId, CancellationToken ct = default)
    {
        var entities = await _context.ExecutionRuns
            .Where(e => e.ProjectId == projectId)
            .OrderByDescending(e => e.StartedAt)
            .ToListAsync(ct);
        return entities.Select(Deserialize).ToList();
    }

    public async Task<ExecutionRun?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.ExecutionRuns.FindAsync(new object[] { id }, ct);
        return entity is null ? null : Deserialize(entity);
    }

    public async Task<ExecutionRun> CreateAsync(ExecutionRun run, CancellationToken ct = default)
    {
        var entity = Serialize(run);
        _context.ExecutionRuns.Add(entity);
        await _context.SaveChangesAsync(ct);
        return run;
    }

    public async Task<ExecutionRun> UpdateAsync(ExecutionRun run, CancellationToken ct = default)
    {
        var entity = Serialize(run);
        var existing = await _context.ExecutionRuns.FindAsync(new object[] { run.Id }, ct)
            ?? throw new KeyNotFoundException($"ExecutionRun {run.Id} not found");
        _context.Entry(existing).CurrentValues.SetValues(entity);
        existing.ExecutionJson = entity.ExecutionJson;
        await _context.SaveChangesAsync(ct);
        return run;
    }

    public async Task<List<ExecutionRun>> GetRecentAsync(int count = 20, CancellationToken ct = default)
    {
        var entities = await _context.ExecutionRuns
            .OrderByDescending(e => e.StartedAt)
            .Take(count)
            .ToListAsync(ct);
        return entities.Select(Deserialize).ToList();
    }

    private static ExecutionRunEntity Serialize(ExecutionRun run) => new()
    {
        Id = run.Id,
        ProjectId = run.ProjectId,
        ProjectName = run.ProjectName,
        Environment = run.TargetEnvironment.ToString(),
        Status = run.Status.ToString(),
        StartedAt = run.StartedAt,
        CompletedAt = run.CompletedAt,
        SourceFile = run.SourceFile,
        SourceRowCount = run.SourceRowCount,
        ProcessedRowCount = run.ProcessedRowCount,
        IsDryRun = run.IsDryRun,
        ErrorMessage = run.ErrorMessage,
        ExecutionJson = JsonConvert.SerializeObject(run, _jsonSettings)
    };

    private static ExecutionRun Deserialize(ExecutionRunEntity entity)
        => JsonConvert.DeserializeObject<ExecutionRun>(entity.ExecutionJson, _jsonSettings)
           ?? throw new InvalidOperationException($"Cannot deserialize execution run {entity.Id}");
}
