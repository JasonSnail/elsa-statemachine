using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Workflows.Activities.Legacy;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace ElsaStateMachine.Tests.Legacy;

public class LegacyIntegrationTests
{
    [Fact]
    public async Task IncrementProductionCount_CallsLegacyService()
    {
        // 1. Setup Mock
        var mockLegacy = new Mock<ILegacyService>();
        var lotId = "LOT-123";

        // 2. Setup Service Provider
        var services = new ServiceCollection();
        services.AddSingleton(mockLegacy.Object);
        // Add Elsa services required for activity execution
        services.AddElsa();
        var sp = services.BuildServiceProvider();

        // 3. Define Workflow
        var workflow = new IncrementProductionCount
        {
            LotId = new Input<string>(lotId)
        };

        // 4. Run Workflow using WorkflowGraph (Simplified for unit test if possible, or use WorkflowApplication)
        // Since we are testing a single activity, we can sometimes invoke it directly if we had a harness.
        // But let's try populating the context.
        
        // Actually, for simple CodeActivity, we can use a helper if available, but let's try manual context or just trust the Activity structure.
        // A full WorkflowApplication might be heavy but reliable.
        await WorkflowRunner.RunAsync(workflow, sp);

        // 5. Verify call was made
        mockLegacy.Verify(x => x.IncrementProductionCount(lotId), Times.Once);
    }
}

public static class WorkflowRunner
{
    public static async Task RunAsync(IActivity activity, IServiceProvider sp)
    {
        // Use Elsa's built-in IWorkflowRunner
        var runner = sp.GetRequiredService<IWorkflowRunner>();
        await runner.RunAsync(activity);
    }
}
