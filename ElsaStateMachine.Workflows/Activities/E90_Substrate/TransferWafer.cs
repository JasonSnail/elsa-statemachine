using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E90_Substrate;

namespace ElsaStateMachine.Workflows.Activities.E90_Substrate;

/// <summary>
/// Transfers a Wafer to a new location (Unit/Chamber) with state tracking.
/// Records the movement in location history.
/// </summary>
[Activity("ElsaStateMachine.E90.TransferWafer", "SEMI E90", "Transfers a Wafer to a new Unit/Chamber location.", Kind = ActivityKind.Task)]
public class TransferWafer : Activity
{
    [Input(Description = "The Wafer ID.")]
    public Input<string> WaferId { get; set; } = default!;

    [Input(Description = "Target location (e.g., 'PM1', 'Robot1', 'LP1:Slot5').")]
    public Input<string> ToLocation { get; set; } = default!;
    
    [Input(Description = "The Trigger for state transition (TransferIn/TransferOut/StartProcess/CompleteProcess).")]
    public Input<E90Trigger> Trigger { get; set; } = default!;
    
    [Input(Description = "Optional: Recipe ID if processing.")]
    public Input<string?> Recipe { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var waferId = WaferId.Get(context);
        var toLocation = ToLocation.Get(context);
        var trigger = Trigger.Get(context);
        var recipe = Recipe.Get(context);
        
        var domainService = context.GetRequiredService<WaferDomainService>();
        await domainService.TransferWaferAsync(waferId, toLocation, trigger, recipe, context.CancellationToken);
    }
}
