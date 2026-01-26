using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E90_Substrate;

namespace ElsaStateMachine.Workflows.Activities.E90_Substrate;

[Activity("ElsaStateMachine.E90.UpdateWaferState", "SEMI E90", "Updates Wafer State (Transfer/Process).", Kind = ActivityKind.Task)]
public class UpdateWaferState : Activity
{
    [Input(Description = "The Wafer ID.")]
    public Input<string> WaferId { get; set; } = default!;

    [Input(Description = "The Trigger to fire (TransferIn/StartProcess/CompleteProcess/TransferOut).")]
    public Input<E90Trigger> Trigger { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var waferId = WaferId.Get(context);
        var trigger = Trigger.Get(context);
        var domainService = context.GetRequiredService<WaferDomainService>();

        await domainService.UpdateWaferStateAsync(waferId, trigger, context.CancellationToken);
    }
}
