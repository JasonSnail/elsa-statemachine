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

public class FoupWorkflow : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        // Inputs
        var carrierId = new Variable<string>();
        var payload = new Variable<object>();

        // 1. State: ReadyToLoad
        var readyToLoad = new Sequence
        {
            Activities =
            {
                new WriteLine("[FoupWorkflow] State: ReadyToLoad"),
                new WaitGemEvent
                {
                     SignalName = new("LOAD_REQUEST"),
                     Result = new Output<object>(payload)
                },
                 new Inline(context => 
                 {
                     var p = payload.Get(context);
                     if (p is Dictionary<string, object> dict && dict.TryGetValue("CarrierID", out var cid))
                         carrierId.Set(context, cid?.ToString() ?? "Unknown");
                     else 
                         carrierId.Set(context, "Unknown");
                 }),
            }
        };

        // 2. State: FoupClamped
        var foupClampedBody = new Sequence
        {
            Activities =
            {
                new WriteLine(context => $"[FoupWorkflow] State: FoupClamped. Carrier: {carrierId.Get(context)}"),
                new UpdateSemiState
                {
                      EntityType = new("Carrier"),
                      EntityId = new(context => carrierId.Get(context) ?? "Unknown"),
                      State = new("InService")
                },
                new Inline(context => 
                {
                     var cid = carrierId.Get(context);
                     var lotId = "L-" + cid; 
                     context.SetVariable("LotID", lotId);
                     context.SetVariable("WaferList", new List<string> { "W1", "W2" }); 
                }),
                new DispatchWorkflow
                {
                    WorkflowDefinitionId = new("LotWorkflow"),
                    Input = new(context => new Dictionary<string, object>
                    {
                        ["LotId"] = context.GetVariable<string>("LotID"),
                        ["WaferList"] = context.GetVariable<List<string>>("WaferList")
                    })
                }
            }
        };

        var waitForLotFinish = new WaitGemEvent
        {
             SignalName = new("JOB_COMPLETE"),
             CorrelationId = new(context => carrierId.Get(context)) 
        };
        waitForLotFinish.CorrelationId = new(context => context.GetVariable<string>("LotID"));

        // 3. State: ReadyToUnload
        var readyToUnload = new Sequence
        {
            Activities =
            {
                 new WriteLine(context => $"[FoupWorkflow] State: ReadyToUnload. Carrier {carrierId.Get(context)} processing finished."),
                 new UpdateSemiState
                 {
                      EntityType = new("Carrier"),
                      EntityId = new(context => carrierId.Get(context) ?? "Unknown"),
                      State = new("UnloadReq") 
                 }
            }
        };

        builder.Root = new Flowchart
        {
            Variables = { carrierId, payload },
            Activities = { readyToLoad, foupClampedBody, waitForLotFinish, readyToUnload },
            Connections = 
            {
                new Connection(readyToLoad, foupClampedBody),
                new Connection(foupClampedBody, waitForLotFinish),
                new Connection(waitForLotFinish, readyToUnload)
            }
        };
    }
}
