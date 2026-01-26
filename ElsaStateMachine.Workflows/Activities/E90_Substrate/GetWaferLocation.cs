using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E90_Substrate;

/// <summary>
/// Gets the current location of a Wafer.
/// </summary>
[Activity("ElsaStateMachine.E90.GetWaferLocation", "SEMI E90", "Gets the current location of a Wafer.", Kind = ActivityKind.Task)]
public class GetWaferLocation : Activity<string>
{
    [Input(Description = "The Wafer ID.")]
    public Input<string> WaferId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var waferId = WaferId.Get(context);
        var domainService = context.GetRequiredService<WaferDomainService>();
        var location = await domainService.GetCurrentLocationAsync(waferId, context.CancellationToken);
        context.SetResult(location);
    }
}
