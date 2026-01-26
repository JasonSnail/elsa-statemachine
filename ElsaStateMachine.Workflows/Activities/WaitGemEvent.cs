using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Attributes;
using ElsaStateMachine.Core.Models;
using ElsaStateMachine.Core.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Activities;

[ActivityDefinition("WaitGemEvent")]
[Activity("WaitGemEvent", "Gem", "Waits for a specific GEM event signal.", Kind = ActivityKind.Task)]
public class WaitGemEvent : Activity<object>
{
    [Input(Description = "The name of the GEM signal to wait for.")]
    public Input<string> SignalName { get; set; } = default!;

    [Input(Description = "The correlation ID (e.g. CarrierID, WaferID) to bind this wait to.")]
    public Input<string?> CorrelationId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var signalName = SignalName.Get(context);
        var correlationId = CorrelationId.GetOrDefault(context);
        
        System.Console.WriteLine($"[WaitGemEvent] Executing. Waiting for signal: {signalName}, Correlation: {correlationId}");

        // 1. Check Pending Store
        var store = context.GetRequiredService<IPendingSignalStore>();
        GemSignal? pendingSignal = null;
        
        if (string.IsNullOrEmpty(correlationId))
        {
             // Wildcard match
             pendingSignal = await store.ConsumeAnyAsync(signalName, context.CancellationToken);
        }
        else
        {
             pendingSignal = await store.ConsumeAsync(signalName, correlationId, context.CancellationToken);
        }

        if (pendingSignal != null)
        {
            System.Console.WriteLine($"[WaitGemEvent] Found pending signal! Resuming immediately.");
            context.Set(Result, pendingSignal.Data); // Return data as result
            await context.CompleteActivityAsync();
            return;
        }
        
        // 2. Create Bookmark with composite payload
        var bookmarkPayload = new WaitGemEventPayload(signalName, correlationId);
        context.CreateBookmark(bookmarkPayload, OnResumed);
    }

    private async ValueTask OnResumed(ActivityExecutionContext context)
    {
        // Cleanup store to avoid zombies
        var signalName = SignalName.Get(context);
        var correlationId = CorrelationId.GetOrDefault(context);
        var store = context.GetRequiredService<IPendingSignalStore>();
        
        if (string.IsNullOrEmpty(correlationId))
             await store.ConsumeAnyAsync(signalName, context.CancellationToken);
        else
             await store.ConsumeAsync(signalName, correlationId, context.CancellationToken);

        var input = context.WorkflowInput;
        context.SetResult(input);
        await context.CompleteActivityAsync();
    }
}

public record WaitGemEventPayload(string Signal, string? CorrelationId);
