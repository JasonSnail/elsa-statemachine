using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;

namespace ElsaStateMachine.Workflows.Activities.E40_ProcessJob;

[Activity("ElsaStateMachine.E40.CreateProcessJob", "SEMI E40", "Creates a new Process Job within a Control Job.", Kind = ActivityKind.Task)]
public class CreateProcessJob : Activity<string>
{
    [Input(Description = "The Control Job ID this Process Job belongs to.")]
    public Input<string> ControlJobId { get; set; } = default!;

    [Input(Description = "The Recipe ID.")]
    public Input<string> RecipeId { get; set; } = default!;

    [Input(Description = "Optional: Process Job ID. If empty, generated.")]
    public Input<string?> ProcessJobId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var cjId = ControlJobId.Get(context);
        var recipeId = RecipeId.Get(context);
        var pjId = ProcessJobId.Get(context);

        if (string.IsNullOrEmpty(pjId)) pjId = Guid.NewGuid().ToString();

        var domainService = context.GetRequiredService<JobDomainService>();
        var pj = await domainService.CreateProcessJobAsync(pjId, cjId, recipeId, context.CancellationToken);

        context.SetResult(pj.Id);
    }
}
