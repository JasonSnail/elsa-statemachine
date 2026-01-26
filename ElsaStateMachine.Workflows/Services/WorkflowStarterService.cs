using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Parameters;
using ElsaStateMachine.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Services;

/// <summary>
/// Background service that monitors pending signals and starts workflows.
/// Uses IServiceScopeFactory to create scopes for Scoped Elsa services.
/// </summary>
public class WorkflowStarterService(
    IPendingSignalStore pendingStore,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    private readonly IPendingSignalStore _pendingStore = pendingStore;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Poll for LOAD_REQUEST signals
            var signals = _pendingStore.GetPendingSignals("LOAD_REQUEST");
            
            foreach (var signal in signals)
            {
                System.Console.WriteLine($"[WorkflowStarter] Found pending LOAD_REQUEST {signal.CorrelationId}. Triggering FoupWorkflow start.");
                
                // Create a scope to get the scoped IWorkflowRuntime
                using (var scope = _scopeFactory.CreateScope())
                {
                    var workflowRuntime = scope.ServiceProvider.GetRequiredService<IWorkflowRuntime>();
                    
#pragma warning disable CS0618 // Type or member is obsolete
                    await workflowRuntime.StartWorkflowAsync("FoupWorkflow", new StartWorkflowRuntimeParams());
#pragma warning restore CS0618
                }
                
                // Small delay to allow consumption
                await Task.Delay(100, stoppingToken);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }
}
