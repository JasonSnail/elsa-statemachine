using Elsa.Workflows.Runtime;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using ElsaStateMachine.Workflows.Activities; // For WaitGemEventPayload
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Services;

/// <summary>
/// Publishes signals to Elsa workflows using the Stimulus API.
/// Implements Store-First pattern to prevent race conditions.
/// </summary>
public class ElsaSignalPublisher(
    IStimulusSender stimulusSender,
    IPendingSignalStore pendingStore) : ISignalPublisher
{
    private readonly IStimulusSender _stimulusSender = stimulusSender;
    private readonly IPendingSignalStore _pendingStore = pendingStore;

    public async Task PublishSignalAsync(
        string signalName, 
        Dictionary<string, object> payload, 
        string? correlationId = null, 
        CancellationToken cancellationToken = default)
    {
        // 1. Store in Pending Store FIRST (Store-First Pattern)
        var gemSignal = new GemSignal 
        { 
            EventName = signalName, 
            CorrelationId = correlationId,
            Data = payload 
        };
        
        await _pendingStore.AddAsync(gemSignal, cancellationToken);
        Console.WriteLine($"[SignalPublisher] Stored signal {signalName} in Pending Store. Sending Stimulus...");

        // 2. Construct the Bookmark Payload
        var bookmarkPayload = new WaitGemEventPayload(signalName, correlationId);
        
        // 3. Send Stimulus
        var activityTypeName = "WaitGemEvent";
        var metadata = new StimulusMetadata { Input = payload };
        
        await _stimulusSender.SendAsync(activityTypeName, bookmarkPayload, metadata, cancellationToken);
        
        Console.WriteLine($"[SignalPublisher] Stimulus sent.");
    }

    public async Task PublishAsync(string signalName, string correlationId, object? data = null)
    {
        var payload = ConvertToPayload(data);
        await PublishSignalAsync(signalName, payload, correlationId);
    }

    public async Task PublishAsync(string signalName, object? data = null)
    {
        var payload = ConvertToPayload(data);
        await PublishSignalAsync(signalName, payload, null);
    }

    public async Task PublishBroadcastAsync(string signalName, object? data = null)
    {
        // Broadcast is done by sending without correlation - the Elsa runtime
        // will deliver to all matching bookmarks
        var payload = ConvertToPayload(data);
        
        Console.WriteLine($"[SignalPublisher] Broadcasting signal {signalName}...");
        
        var bookmarkPayload = new WaitGemEventPayload(signalName, null);
        var activityTypeName = "WaitGemEvent";
        var metadata = new StimulusMetadata { Input = payload };
        
        await _stimulusSender.SendAsync(activityTypeName, bookmarkPayload, metadata);
        
        Console.WriteLine($"[SignalPublisher] Broadcast complete.");
    }

    private static Dictionary<string, object> ConvertToPayload(object? data)
    {
        if (data == null) return new Dictionary<string, object>();
        
        if (data is Dictionary<string, object> dict) return dict;
        
        // Try to convert object to dictionary using reflection
        var result = new Dictionary<string, object>();
        foreach (var prop in data.GetType().GetProperties())
        {
            var value = prop.GetValue(data);
            if (value != null)
            {
                result[prop.Name] = value;
            }
        }
        return result;
    }
}
