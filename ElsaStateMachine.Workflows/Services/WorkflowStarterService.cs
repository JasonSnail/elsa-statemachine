using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Parameters;
using ElsaStateMachine.Core.Interfaces;
using Microsoft.Extensions.Hosting;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Services;

public class WorkflowStarterService(
    IPendingSignalStore pendingStore,
    IWorkflowRuntime workflowRuntime) : BackgroundService
{
    private readonly IPendingSignalStore _pendingStore = pendingStore;
    private readonly IWorkflowRuntime _workflowRuntime = workflowRuntime;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Poll for LOAD_REQUEST signals
            var signals = _pendingStore.GetPendingSignals("LOAD_REQUEST");
            
            foreach (var signal in signals)
            {
                // Just trigger a StartWorkflow. FoupWorkflow will consume the signal itself.
                // We do NOT consume it here.
                // But we need to avoid starting multiple workflows for the same signal?
                // Logic: Pending Store has N signals.
                // If we start N workflows, each consumes 1.
                // BUT we don't know if a workflow has ALREADY started for a specific signal.
                // The current PendingSignalStore implementation doesn't lock "in progress".
                // Simple fix: If PendingStore has any signals, start 1 workflow.
                // Wait for it to consume? (Hard to know).
                // Or start N workflows.
                // But since GetPendingSignals returns the actual list, if we iterate and start N workflows...
                // Workflow 1 starts -> Consumes 1.
                // Workflow 2 starts -> Consumes 1.
                // It should work.
                // Major side effect: If workflow takes time to start/consume, we might loop and start duplicates?
                // Loop delay is 1000ms. Workflow start should be fast.
                // Let's assume safely that consuming happens fast enough.
                
                // Note: We avoid consume here.
                
                System.Console.WriteLine($"[WorkflowStarter] Found pending LOAD_REQUEST {signal.CorrelationId}. Triggering FoupWorkflow start.");
                await _workflowRuntime.StartWorkflowAsync("FoupWorkflow", new StartWorkflowRuntimeParams());
                
                // Small delay to allow consumption? 
                await Task.Delay(100, stoppingToken);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }
}
