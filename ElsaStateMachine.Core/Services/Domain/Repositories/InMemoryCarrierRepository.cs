using System.Collections.Concurrent;
using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public class InMemoryCarrierRepository : ICarrierRepository
{
    // Thread-safe dictionary for simulation
    private static readonly ConcurrentDictionary<string, Carrier> _store = new();

    public Task<Carrier?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var carrier);
        return Task.FromResult(carrier);
    }

    public Task SaveAsync(Carrier carrier, CancellationToken cancellationToken = default)
    {
        _store.AddOrUpdate(carrier.Id, carrier, (key, oldValue) => carrier);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<Carrier>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.Values.AsEnumerable());
    }
}
