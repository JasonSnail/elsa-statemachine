using ElsaStateMachine.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Core.Interfaces;

public interface IPendingSignalStore
{
    Task AddAsync(GemSignal signal, CancellationToken cancellationToken = default);
    Task<GemSignal?> ConsumeAsync(string signalName, string correlationId, CancellationToken cancellationToken = default);
    
    // New method for starter service
    IEnumerable<GemSignal> GetPendingSignals(string signalName);
    Task<GemSignal?> ConsumeAnyAsync(string signalName, CancellationToken cancellationToken = default);
}
