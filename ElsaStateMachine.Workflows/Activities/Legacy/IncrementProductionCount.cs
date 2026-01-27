using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Workflows.Activities.Legacy;

/// <summary>
/// Increments production count via the Legacy Service Facade.
/// </summary>
public class IncrementProductionCount : CodeActivity
{
    [Input(Description = "The Lot ID to increment count for.")]
    public Input<string> LotId { get; set; } = default!;

    protected override void Execute(ActivityExecutionContext context)
    {
        var lotId = LotId.Get(context);
        var legacyService = context.GetRequiredService<ILegacyService>();

        legacyService.IncrementProductionCount(lotId);
        
        // Log for visibility
        Console.WriteLine($"[Elsa] Activity Triggered Legacy Increment for Lot {lotId}");
    }
}
