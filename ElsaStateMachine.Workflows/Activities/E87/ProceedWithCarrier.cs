using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E87_Carrier;

namespace ElsaStateMachine.Workflows.Activities.E87;

[Activity("ElsaStateMachine.E87.ProceedWithCarrier", "SEMI E87", "Proceeds with Carrier Processing (Requires Auto Mode check).", Kind = ActivityKind.Task)]
public class ProceedWithCarrier : Activity
{
    [Input(Description = "The Carrier ID.")]
    public Input<string> CarrierId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var carrierId = CarrierId.Get(context);
        var domainService = context.GetRequiredService<CarrierDomainService>();

        // This WILL THROW if AccessMode is not Auto (enforced by Stateless)
        await domainService.UpdateStateAsync(carrierId, E87Trigger.ProceedWithCarrier, context.CancellationToken);
    }
}
