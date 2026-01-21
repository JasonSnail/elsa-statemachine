using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using ElsaStateMachine.Workflows.Activities;
using System.Collections.Generic;

namespace ElsaStateMachine.Workflows.Workflows;

public class WaferWorkflow : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        // Inputs
        var waferId = new Variable<string>();

        // Activities (States)

        // 1. State: Ready
        var readyState = new Sequence
        {
            Activities = 
            {
                 new WriteLine(context => $"[WaferWorkflow] Started for Wafer: {waferId.Get(context)}"),
                 new UpdateSemiState
                 {
                      EntityType = new("Wafer"), 
                      EntityId = new(context => waferId.Get(context) ?? "Unknown"),
                      State = new("Ready")
                 }
            }
        };

        // 2. State: Processing (Transition logic)
        var processingState = new Sequence
        {
            Activities = 
            {
                new WriteLine(context => $"[WaferWorkflow] Wafer {waferId.Get(context)} moving to Process Chamber..."),
                 new UpdateSemiState
                 {
                      EntityType = new("Wafer"),
                      EntityId = new(context => waferId.Get(context) ?? "Unknown"),
                      State = new("Processing")
                 }
            }
        };

        // 3. Transition: Wait for Processed
        var waitForProcessed = new WaitGemEvent
        {
            SignalName = new("WAFER_PROCESSED"),
            CorrelationId = new(context => waferId.Get(context))
        };

        // 4. State: Processed
        var processedState = new Sequence
        {
            Activities =
            {
                 new UpdateSemiState
                 {
                      EntityType = new("Wafer"),
                      EntityId = new(context => waferId.Get(context) ?? "Unknown"),
                      State = new("Processed")
                 },
                new WriteLine(context => $"[WaferWorkflow] Wafer {waferId.Get(context)} Processed.")
            }
        };

        builder.Root = new Flowchart
        {
            Variables = { waferId },
            Activities = { readyState, processingState, waitForProcessed, processedState },
            Connections = 
            {
                new Connection(readyState, processingState),
                new Connection(processingState, waitForProcessed),
                new Connection(waitForProcessed, processedState)
            }
        };
    }
}
