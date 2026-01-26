using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E87_Carrier;

namespace ElsaStateMachine.Workflows.Activities.E87;

[Activity("ElsaStateMachine.E87.CancelCarrier", "SEMI E87", "Cancels the Carrier Processing (Transitions to ReadyToUnload).", Kind = ActivityKind.Task)]
public class CancelCarrier : Activity
{
    [Input(Description = "The Carrier ID to cancel.")]
    public Input<string> CarrierId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var carrierId = CarrierId.Get(context);
        var domainService = context.GetRequiredService<CarrierDomainService>();

        await domainService.UpdateStateAsync(carrierId, E87Trigger.CancelCarrier, context.CancellationToken);
    }
}
