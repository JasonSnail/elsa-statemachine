using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E94_ControlJob;

[Activity("ElsaStateMachine.E94.CreateControlJob", "SEMI E94", "Creates a new Control Job.", Kind = ActivityKind.Task)]
public class CreateControlJob : Activity<string>
{
    [Input(Description = "The Carrier ID associated with this job.")]
    public Input<string> CarrierId { get; set; } = default!;

    [Input(Description = "Optional: Specify Control Job ID. If empty, a GUID is generated.")]
    public Input<string?> ControlJobId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var carrierId = CarrierId.Get(context);
        var cjId = ControlJobId.Get(context);

        if (string.IsNullOrEmpty(cjId)) cjId = Guid.NewGuid().ToString();

        var domainService = context.GetRequiredService<JobDomainService>();
        var cj = await domainService.CreateControlJobAsync(cjId, carrierId, context.CancellationToken);

        // Return the CJ ID
        context.SetResult(cj.Id);
    }
}
