using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E87_Carrier;

namespace ElsaStateMachine.Workflows.Activities.E87;

[Activity("ElsaStateMachine.E87.SetAccessMode", "SEMI E87", "Sets the Carrier Access Mode (Manual/Auto).", Kind = ActivityKind.Task)]
public class SetAccessMode : Activity
{
    [Input(Description = "The Carrier ID.")]
    public Input<string> CarrierId { get; set; } = default!;

    [Input(Description = "The Access Mode (Manual/Auto).")]
    public Input<E87AccessMode> Mode { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var carrierId = CarrierId.Get(context);
        var mode = Mode.Get(context);
        var domainService = context.GetRequiredService<CarrierDomainService>();

        await domainService.SetAccessModeAsync(carrierId, mode, context.CancellationToken);
    }
}
