using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;

namespace ElsaStateMachine.Workflows.Activities.E94_ControlJob;

[Activity("ElsaStateMachine.E94.ResumeControlJob", "SEMI E94", "Resumes a Paused Control Job.", Kind = ActivityKind.Task)]
public class ResumeControlJob : Activity
{
    [Input(Description = "The Control Job ID.")]
    public Input<string> ControlJobId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var cjId = ControlJobId.Get(context);
        var domainService = context.GetRequiredService<JobDomainService>();

        await domainService.UpdateControlJobStateAsync(cjId, E94Trigger.Resume, context.CancellationToken);
    }
}
