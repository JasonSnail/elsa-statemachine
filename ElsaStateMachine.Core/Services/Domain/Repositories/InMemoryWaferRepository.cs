using System.Collections.Concurrent;
using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public class InMemoryWaferRepository : IWaferRepository
{
    // Instance-based storage for proper test isolation
    private readonly ConcurrentDictionary<string, Wafer> _store = new();

    public Task<Wafer?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var wafer);
        return Task.FromResult(wafer);
    }

    public Task SaveAsync(Wafer wafer, CancellationToken cancellationToken = default)
    {
        _store.AddOrUpdate(wafer.Id, wafer, (key, oldValue) => wafer);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<Wafer>> GetByCarrierAsync(string carrierId, CancellationToken cancellationToken = default)
    {
        var wafers = _store.Values.Where(w => w.CarrierId == carrierId);
        return Task.FromResult(wafers);
    }
}

