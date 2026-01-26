using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;

namespace ElsaStateMachine.Workflows.Activities.E94_ControlJob;

[Activity("ElsaStateMachine.E94.PauseControlJob", "SEMI E94", "Pauses a Control Job (and typically its Process Jobs).", Kind = ActivityKind.Task)]
public class PauseControlJob : Activity
{
    [Input(Description = "The Control Job ID.")]
    public Input<string> ControlJobId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var cjId = ControlJobId.Get(context);
        var domainService = context.GetRequiredService<JobDomainService>();

        await domainService.UpdateControlJobStateAsync(cjId, E94Trigger.Pause, context.CancellationToken);
    }
}
