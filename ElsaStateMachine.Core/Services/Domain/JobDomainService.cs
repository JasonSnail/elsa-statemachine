using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using ElsaStateMachine.Core.StateMachines.E40_ProcessJob;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;
using Microsoft.Extensions.Logging;

namespace ElsaStateMachine.Core.Services.Domain;

public class JobDomainService
{
    private readonly IJobRepository _repository;
    private readonly ILogger<JobDomainService> _logger;

    public JobDomainService(IJobRepository repository, ILogger<JobDomainService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // --- Control Job Operations ---

    public async Task<ControlJob> CreateControlJobAsync(string cjId, string carrierId, CancellationToken cancellationToken = default)
    {
        var cj = new ControlJob { Id = cjId, CarrierId = carrierId };
        await _repository.SaveControlJobAsync(cj, cancellationToken);
        _logger.LogInformation("ControlJob {CjId} created for Carrier {CarrierId}", cjId, carrierId);
        return cj;
    }

    public async Task UpdateControlJobStateAsync(string cjId, E94Trigger trigger, CancellationToken cancellationToken = default)
    {
        var cj = await _repository.GetControlJobAsync(cjId, cancellationToken);
        if (cj == null) throw new KeyNotFoundException($"ControlJob {cjId} not found");

        var sm = new ControlJobStateMachine(cj.CurrentState);
        
        if (!sm.CanFire(trigger))
        {
            throw new InvalidOperationException($"Cannot fire {trigger} on ControlJob {cjId} in state {cj.CurrentState}");
        }

        sm.Fire(trigger);
        cj.CurrentState = sm.CurrentState;
        cj.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("ControlJob {CjId} transition: {Old} -> {New} via {Trigger}", cjId, sm.CurrentState, cj.CurrentState, trigger);
        await _repository.SaveControlJobAsync(cj, cancellationToken);
        
        // Cascade triggers to PJs? (Optional logic depending on E94 spec)
        // e.g., Stopping CJ stops all PJs.
        if (trigger == E94Trigger.Stop)
        {
             // Implementation of cascading logic... omitted for brevity in this step
        }
    }

    // --- Process Job Operations ---

    public async Task<ProcessJob> CreateProcessJobAsync(string pjId, string cjId, string recipeId, CancellationToken cancellationToken = default)
    {
        // Validate CJ exists
        var cj = await _repository.GetControlJobAsync(cjId, cancellationToken);
        if (cj == null) throw new KeyNotFoundException($"ControlJob {cjId} not found");

        var pj = new ProcessJob 
        { 
            Id = pjId, 
            ControlJobId = cjId,
            RecipeId = recipeId
        };
        
        // Update CJ list
        cj.ProcessJobIds.Add(pjId);
        await _repository.SaveControlJobAsync(cj, cancellationToken);
        
        await _repository.SaveProcessJobAsync(pj, cancellationToken);
        return pj;
    }

    public async Task UpdateProcessJobStateAsync(string pjId, E40Trigger trigger, CancellationToken cancellationToken = default)
    {
        var pj = await _repository.GetProcessJobAsync(pjId, cancellationToken);
        if (pj == null) throw new KeyNotFoundException($"ProcessJob {pjId} not found");

        var sm = new ProcessJobStateMachine(pj.CurrentState);

        if (!sm.CanFire(trigger))
        {
            throw new InvalidOperationException($"Cannot fire {trigger} on ProcessJob {pjId} in state {pj.CurrentState}");
        }

        sm.Fire(trigger);
        pj.CurrentState = sm.CurrentState;
        pj.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("ProcessJob {PjId} transition: {Old} -> {New} via {Trigger}", pjId, sm.CurrentState, pj.CurrentState, trigger);
        await _repository.SaveProcessJobAsync(pj, cancellationToken);
    }

    // --- Query Methods ---

    /// <summary>
    /// 查詢 ControlJob 當前狀態
    /// </summary>
    public async Task<E94State> GetControlJobStateAsync(string cjId, CancellationToken cancellationToken = default)
    {
        var cj = await _repository.GetControlJobAsync(cjId, cancellationToken);
        if (cj == null) throw new KeyNotFoundException($"ControlJob {cjId} not found");
        return cj.CurrentState;
    }

    /// <summary>
    /// 查詢 ProcessJob 當前狀態
    /// </summary>
    public async Task<E40State> GetProcessJobStateAsync(string pjId, CancellationToken cancellationToken = default)
    {
        var pj = await _repository.GetProcessJobAsync(pjId, cancellationToken);
        if (pj == null) throw new KeyNotFoundException($"ProcessJob {pjId} not found");
        return pj.CurrentState;
    }

    // --- Cascade Operations ---

    /// <summary>
    /// 停止 ControlJob 並級聯停止所有關聯的 ProcessJobs
    /// </summary>
    public async Task StopControlJobWithCascadeAsync(string cjId, CancellationToken cancellationToken = default)
    {
        var cj = await _repository.GetControlJobAsync(cjId, cancellationToken);
        if (cj == null) throw new KeyNotFoundException($"ControlJob {cjId} not found");

        // 1. Stop the ControlJob itself
        var cjSm = new ControlJobStateMachine(cj.CurrentState);
        if (cjSm.CanFire(E94Trigger.Stop))
        {
            cjSm.Fire(E94Trigger.Stop);
            cj.CurrentState = cjSm.CurrentState;
            cj.LastUpdated = DateTime.UtcNow;
            await _repository.SaveControlJobAsync(cj, cancellationToken);
            _logger.LogInformation("ControlJob {CjId} stopped", cjId);
        }

        // 2. Cascade Stop to all ProcessJobs
        var processJobs = await _repository.GetProcessJobsByControlJobAsync(cjId, cancellationToken);
        foreach (var pj in processJobs)
        {
            var pjSm = new ProcessJobStateMachine(pj.CurrentState);
            if (pjSm.CanFire(E40Trigger.Stop))
            {
                pjSm.Fire(E40Trigger.Stop);
                pj.CurrentState = pjSm.CurrentState;
                pj.LastUpdated = DateTime.UtcNow;
                await _repository.SaveProcessJobAsync(pj, cancellationToken);
                _logger.LogInformation("ProcessJob {PjId} cascade-stopped from ControlJob {CjId}", pj.Id, cjId);
            }
        }
    }
}
