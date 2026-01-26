using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E90_Substrate;

[Activity("ElsaStateMachine.E90.TrackWafer", "SEMI E90", "Creates or tracks a Wafer (Initial state: AtSource).", Kind = ActivityKind.Task)]
public class TrackWafer : Activity<string>
{
    [Input(Description = "The Wafer ID.")]
    public Input<string> WaferId { get; set; } = default!;

    [Input(Description = "The Parent Carrier ID.")]
    public Input<string> CarrierId { get; set; } = default!;
    
    [Input(Description = "Slot Number.")]
    public Input<int> Slot { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var waferId = WaferId.Get(context);
        var carrierId = CarrierId.Get(context);
        var slot = Slot.Get(context);

        var domainService = context.GetRequiredService<WaferDomainService>();
        var wafer = await domainService.CreateOrGetWaferAsync(waferId, carrierId, slot, context.CancellationToken);

        context.SetResult(wafer.Id);
    }
}
