using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E90_Substrate;

/// <summary>
/// Gets the location history of a Wafer.
/// </summary>
[Activity("ElsaStateMachine.E90.GetWaferHistory", "SEMI E90", "Gets the complete location history of a Wafer.", Kind = ActivityKind.Task)]
public class GetWaferHistory : Activity<IEnumerable<WaferLocationRecord>>
{
    [Input(Description = "The Wafer ID.")]
    public Input<string> WaferId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var waferId = WaferId.Get(context);
        var domainService = context.GetRequiredService<WaferDomainService>();
        var history = await domainService.GetLocationHistoryAsync(waferId, context.CancellationToken);
        context.SetResult(history);
    }
}
