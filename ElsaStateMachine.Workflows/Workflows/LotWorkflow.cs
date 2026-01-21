using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using ElsaStateMachine.Workflows.Activities;
using System.Collections.Generic;

namespace ElsaStateMachine.Workflows.Workflows;

public class LotWorkflow : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        // Inputs
        var lotId = new Variable<string>();
        var waferList = new Variable<List<string>>(); 
        var payload = new Variable<object>();

        // Activities (States)

        // 1. State: Queued
        var queuedState = new Sequence
        {
            Activities = 
            {
                 new WriteLine(context => $"[LotWorkflow] Started for Lot: {lotId.Get(context)}"),
                 new UpdateSemiState
                 {
                      EntityType = new("ExJob"), 
                      EntityId = new(context => lotId.Get(context) ?? "Unknown"),
                      State = new("Queued")
                 }
            }
        };

        // 2. Transition: Wait for Start
        var waitForProcessing = new WaitGemEvent
        {
             SignalName = new("JOB_START"),
             CorrelationId = new(context => lotId.Get(context)),
             Result = new Output<object>(payload)
        };

        // 3. State: Processing
        var processingState = new Sequence
        {
            Activities =
            {
                 new UpdateSemiState
                 {
                      EntityType = new("ExJob"),
                      EntityId = new(context => lotId.Get(context) ?? "Unknown"),
                      State = new("Processing")
                 },
                new WriteLine(context => $"[LotWorkflow] Lot {lotId.Get(context)} Processing started."),
                
                // Spawn Wafer Workflows
                new ForEach<string>
                {
                    Items = new(context => waferList.Get(context) ?? new List<string>()),
                    Body = new Sequence
                    {
                        Activities =
                        {
                            new WriteLine(context => $"[LotWorkflow] Spawning WaferWorkflow for {context.GetVariable<string>("CurrentValue")}"),
                            new DispatchWorkflow
                            {
                                WorkflowDefinitionId = new("WaferWorkflow"),
                                Input = new(context => new Dictionary<string, object>
                                {
                                    ["WaferId"] = context.GetVariable<string>("CurrentValue")
                                })
                            }
                        }
                    }
                }
            }
        };

        // 4. Transition: Wait for Complete
        var waitForComplete = new WaitGemEvent
        {
             SignalName = new("JOB_COMPLETE"),
             CorrelationId = new(context => lotId.Get(context)),
             Result = new Output<object>(payload)
        };

        // 5. State: Completed
        var completedState = new Sequence
        {
            Activities =
            {
                 new UpdateSemiState
                 {
                      EntityType = new("ExJob"),
                      EntityId = new(context => lotId.Get(context) ?? "Unknown"),
                      State = new("Completed")
                 },
                new WriteLine(context => $"[LotWorkflow] Lot {lotId.Get(context)} Completed."),
            }
        };

        builder.Root = new Flowchart
        {
            Variables = { lotId, waferList, payload },
            Activities = { queuedState, waitForProcessing, processingState, waitForComplete, completedState },
            Connections = 
            {
                new Connection(queuedState, waitForProcessing),
                new Connection(waitForProcessing, processingState),
                new Connection(processingState, waitForComplete),
                new Connection(waitForComplete, completedState)
            }
        };
    }
}
