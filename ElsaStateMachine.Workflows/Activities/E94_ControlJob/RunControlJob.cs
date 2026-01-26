using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;

namespace ElsaStateMachine.Workflows.Activities.E94_ControlJob;

[Activity("ElsaStateMachine.E94.RunControlJob", "SEMI E94", "Starts the Control Job (Transitions to Executing).", Kind = ActivityKind.Task)]
public class RunControlJob : Activity
{
    [Input(Description = "The Control Job ID.")]
    public Input<string> ControlJobId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var cjId = ControlJobId.Get(context);
        var domainService = context.GetRequiredService<JobDomainService>();

        // Select then Start? Or direct Start?
        // Typically Selected -> Executing
        // Let's assume we select it first if needed, or just Fire Start triggers logic.
        // Wait, E94StateMachine: Selected -> Start -> Executing.
        // Queued -> Select -> Selected.
        // So we must Select first.
        
        // Let's do a sequence here for simplicity of the Activity user
        // OR make separate activities.
        // E94 says Select is explicit.
        // Let's try to do both if needed? 
        // No, let's keep it clean. Just fire 'Start'. 
        // If state is Queued, Start is NOT permitted. 
        // So user must use SelectControlJob activity first.
        
        // Wait, to be user friendly, maybe this activity "Run" implies getting it ready and running.
        // But for strictness, let's fire Start.
        // But I will create 'SelectControlJob' activity separately?
        // Or just one 'StartControlJob' that handles transition from Queued -> Selected -> Executing?
        
        // Let's implement robust login in 'RunControlJob':
        // If Queued -> Fire Select.
        // Then Fire Start.
        
        // How to check state? DomainService doesn't expose state check publicy in one go?
        // I can catch exception? Or extending DomainService.
        
        // Let's modify JobDomainService execution logic to be smarter or just chain calls here.
        // Better: let's chain triggers.
        
        try 
        {
            await domainService.UpdateControlJobStateAsync(cjId, E94Trigger.Select, context.CancellationToken);
        }
        catch { /* Ignore if already Selected */ }

        await domainService.UpdateControlJobStateAsync(cjId, E94Trigger.Start, context.CancellationToken);
    }
}
