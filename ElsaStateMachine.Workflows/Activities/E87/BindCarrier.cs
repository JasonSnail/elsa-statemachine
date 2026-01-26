using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E87;

/// <summary>
/// Binds a Carrier to a Port.
/// This activity encapsulates the full Bind business logic:
/// - Auto-creates Carrier if not exists
/// - Advances state through Arrival -> IdRead -> Bind as needed
/// </summary>
[Activity("ElsaStateMachine.E87.BindCarrier", "SEMI E87", "Binds a Carrier to a Port.", Kind = ActivityKind.Task)]
public class BindCarrier : Activity
{
    [Input(Description = "The Carrier ID to bind.")]
    public Input<string> CarrierId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var carrierId = CarrierId.Get(context);
        var domainService = context.GetRequiredService<CarrierDomainService>();

        // 使用封裝的業務方法，無需 try-catch 多步驟觸發
        await domainService.BindCarrierAsync(carrierId, context.CancellationToken);
    }
}
