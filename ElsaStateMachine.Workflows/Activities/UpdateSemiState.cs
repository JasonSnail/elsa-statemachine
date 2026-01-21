using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Interfaces;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Activities;

[Activity("ElsaStateMachine.UpdateSemiState", "Gem", "Updates the semiconductor state (Carrier or Job).", Kind = ActivityKind.Task)]
public class UpdateSemiState : Activity
{
    [Input(Description = "The ID of the Carrier or Job.")]
    public Input<string> EntityId { get; set; } = default!;

    [Input(Description = "The type of entity: Carrier or Job.")]
    public Input<string> EntityType { get; set; } = default!;

    [Input(Description = "The new state.")]
    public Input<string> State { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var entityId = EntityId.Get(context);
        var type = EntityType.Get(context);
        var state = State.Get(context);

        var stateService = context.GetRequiredService<ISemiconductorStateService>();

        if (type?.ToLower() == "carrier")
        {
            stateService.UpdateCarrierState(entityId, state);
        }
        else if (type?.ToLower() == "job")
        {
            stateService.UpdateJobState(entityId, state);
        }

        await context.CompleteActivityAsync();
    }
}
