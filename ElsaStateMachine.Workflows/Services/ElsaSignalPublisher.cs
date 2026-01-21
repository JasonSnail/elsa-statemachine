using Elsa.Workflows.Runtime;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using ElsaStateMachine.Workflows.Activities; // For WaitGemEventPayload
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Services;

public class ElsaSignalPublisher(
    IStimulusSender stimulusSender,
    IPendingSignalStore pendingStore) : ISignalPublisher
{
    private readonly IStimulusSender _stimulusSender = stimulusSender;
    private readonly IPendingSignalStore _pendingStore = pendingStore;

    public async Task PublishSignalAsync(string signalName, Dictionary<string, object> payload, string? correlationId = null, CancellationToken cancellationToken = default)
    {
        // 1. Store in Pending Store FIRST (Store-First Pattern)
        var gemSignal = new GemSignal 
        { 
            EventName = signalName, 
            CorrelationId = correlationId,
            Data = payload 
        };
        
        await _pendingStore.AddAsync(gemSignal, cancellationToken);
        System.Console.WriteLine($"[SignalPublisher] Stored signal {signalName} in Pending Store. Sending Stimulus...");

        // 2. Construct the Bookmark Payload
        var bookmarkPayload = new WaitGemEventPayload(signalName, correlationId);
        
        // 3. Send Stimulus
        var activityTypeName = "WaitGemEvent";
        var metadata = new StimulusMetadata { Input = payload };
        
        await _stimulusSender.SendAsync(activityTypeName, bookmarkPayload, metadata, cancellationToken);
        
        System.Console.WriteLine($"[SignalPublisher] Stimulus sent.");
    }
}
