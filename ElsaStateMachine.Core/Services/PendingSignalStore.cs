using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Core.Services;

public class PendingSignalStore : IPendingSignalStore
{
    // Key: CorrelationId, Value: List of Signals (Using ConcurrentBag for thread safety)
    private readonly ConcurrentDictionary<string, ConcurrentBag<GemSignal>> _store = new();

    public Task AddAsync(GemSignal signal, CancellationToken cancellationToken = default)
    {
        var key = signal.CorrelationId ?? string.Empty;
        var bag = _store.GetOrAdd(key, _ => new ConcurrentBag<GemSignal>());
        bag.Add(signal);
        
        System.Console.WriteLine($"[PendingStore] Added signal {signal.EventName} for CorrelationID='{key}'");
        return Task.CompletedTask;
    }

    public Task<GemSignal?> ConsumeAsync(string signalName, string correlationId, CancellationToken cancellationToken = default)
    {
        if (!_store.TryGetValue(correlationId ?? string.Empty, out var bag))
            return Task.FromResult<GemSignal?>(null);

        // ConcurrentBag doesn't support Remove specific item easily.
        // For atomic consume, we might need a lock or proper queue if order matters.
        // Since we are looking for a SPECIFIC signal name:
        
        lock (bag) 
        {
            // Create a temporary list to find match
            var list = bag.ToList();
            var match = list.FirstOrDefault(s => s.EventName == signalName);

            if (match != null)
            {
                // Rebuild the bag without the match (Inefficient but thread-safe for simple lists)
                // In production, use a better data structure or DB.
                // Assuming low volume of pending signals per wafer.
                
                var newList = new ConcurrentBag<GemSignal>(list.Where(s => s != match));
                _store[correlationId ?? string.Empty] = newList;
                
                System.Console.WriteLine($"[PendingStore] Consumed signal {signalName} for CorrelationID='{correlationId}'");
                return Task.FromResult<GemSignal?>(match);
            }
        }

        return Task.FromResult<GemSignal?>(null);
    }

    public IEnumerable<GemSignal> GetPendingSignals(string signalName)
    {
        // Iterate all bags and find matching signals
        // Note: Snapshot iteration
        return _store.Values
            .SelectMany(bag => bag)
            .Where(s => s.EventName == signalName)
            .ToList();
    }

    public Task<GemSignal?> ConsumeAnyAsync(string signalName, CancellationToken cancellationToken = default)
    {
        // Finds the first signal with matching Name (ignoring correlation key mostly, but we need to remove it from the specific bag)
        foreach (var key in _store.Keys)
        {
             if (_store.TryGetValue(key, out var bag))
             {
                 lock(bag)
                 {
                     var list = bag.ToList();
                     var match = list.FirstOrDefault(s => s.EventName == signalName);
                     if (match != null)
                     {
                         var newList = new ConcurrentBag<GemSignal>(list.Where(s => s != match));
                         _store[key] = newList;
                         System.Console.WriteLine($"[PendingStore] Consumed ANY signal {signalName} from CorrelationID='{key}'");
                         return Task.FromResult<GemSignal?>(match);
                     }
                 }
             }
        }
        return Task.FromResult<GemSignal?>(null);
    }
}
