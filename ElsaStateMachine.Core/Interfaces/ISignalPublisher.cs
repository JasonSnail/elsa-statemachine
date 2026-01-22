using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Interface for publishing signals to Elsa workflows.
/// Supports correlation-based and broadcast signal delivery.
/// </summary>
public interface ISignalPublisher
{
    /// <summary>
    /// Publishes a signal with payload and optional correlation ID.
    /// </summary>
    Task PublishSignalAsync(
        string signalName, 
        Dictionary<string, object> payload, 
        string? correlationId = null, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes a signal to a specific correlated workflow.
    /// </summary>
    Task PublishAsync(string signalName, string correlationId, object? data = null);

    /// <summary>
    /// Publishes a signal without correlation (for singleton workflows or new instances).
    /// </summary>
    Task PublishAsync(string signalName, object? data = null);

    /// <summary>
    /// Broadcasts a signal to all running workflow instances waiting for this signal.
    /// </summary>
    Task PublishBroadcastAsync(string signalName, object? data = null);
}
