using System.Collections.Concurrent;
using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public class InMemoryJobRepository : IJobRepository
{
    private static readonly ConcurrentDictionary<string, ProcessJob> _pjStore = new();
    private static readonly ConcurrentDictionary<string, ControlJob> _cjStore = new();

    public Task<ProcessJob?> GetProcessJobAsync(string id, CancellationToken cancellationToken = default)
    {
        _pjStore.TryGetValue(id, out var job);
        return Task.FromResult(job);
    }

    public Task SaveProcessJobAsync(ProcessJob job, CancellationToken cancellationToken = default)
    {
        _pjStore.AddOrUpdate(job.Id, job, (key, oldValue) => job);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<ProcessJob>> GetProcessJobsByControlJobAsync(string cjId, CancellationToken cancellationToken = default)
    {
        var jobs = _pjStore.Values.Where(pj => pj.ControlJobId == cjId);
        return Task.FromResult(jobs);
    }

    public Task<ControlJob?> GetControlJobAsync(string id, CancellationToken cancellationToken = default)
    {
        _cjStore.TryGetValue(id, out var job);
        return Task.FromResult(job);
    }

    public Task SaveControlJobAsync(ControlJob job, CancellationToken cancellationToken = default)
    {
        _cjStore.AddOrUpdate(job.Id, job, (key, oldValue) => job);
        return Task.CompletedTask;
    }
}
