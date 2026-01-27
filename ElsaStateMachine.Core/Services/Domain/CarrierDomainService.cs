using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using ElsaStateMachine.Core.StateMachines.E87_Carrier;
using ElsaStateMachine.Core.Telemetry;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ElsaStateMachine.Core.Services.Domain;

public class CarrierDomainService
{
    private readonly ICarrierRepository _repository;
    private readonly ILogger<CarrierDomainService> _logger;

    public CarrierDomainService(ICarrierRepository repository, ILogger<CarrierDomainService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Carrier> GetOrCreateAsync(string carrierId, CancellationToken cancellationToken = default)
    {
        var carrier = await _repository.GetAsync(carrierId, cancellationToken);
        if (carrier == null)
        {
            carrier = new Carrier { Id = carrierId };
            await _repository.SaveAsync(carrier, cancellationToken);
        }
        return carrier;
    }

    public async Task UpdateStateAsync(string carrierId, E87Trigger trigger, CancellationToken cancellationToken = default)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Carrier.UpdateState");
        activity?.SetTag("carrier.id", carrierId);
        activity?.SetTag("carrier.trigger", trigger.ToString());

        var carrier = await _repository.GetAsync(carrierId, cancellationToken);
        if (carrier == null) throw new KeyNotFoundException($"Carrier {carrierId} not found");

        activity?.SetTag("carrier.state.initial", carrier.CurrentState.ToString());

        // 1. Rehydrate State Machine
        var sm = new CarrierStateMachine(carrier.CurrentState);
        sm.SetAccessMode(carrier.AccessMode);

        // 2. Fire Trigger
        if (!sm.CanFire(trigger))
        {
            _logger.LogWarning("Cannot fire {Trigger} on Carrier {CarrierId} (State: {State})", trigger, carrierId, carrier.CurrentState);
            activity?.SetStatus(ActivityStatusCode.Error, "Invalid State Transition");
            throw new InvalidOperationException($"Cannot fire {trigger} on Carrier {carrierId} in state {carrier.CurrentState}");
        }

        sm.Fire(trigger);

        // 3. Persist Changes
        carrier.CurrentState = sm.CurrentState;
        carrier.AccessMode = sm.AccessMode; // In case AccessMode changed via trigger side-effects (future)
        carrier.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("Carrier {CarrierId} transition: {OldState} -> {NewState} via {Trigger}", 
            carrierId, sm.CurrentState, carrier.CurrentState, trigger);

        activity?.SetTag("carrier.state.new", carrier.CurrentState.ToString());
        await _repository.SaveAsync(carrier, cancellationToken);
    }
    
    public async Task SetAccessModeAsync(string carrierId, E87AccessMode mode, CancellationToken cancellationToken = default)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Carrier.SetAccessMode");
        activity?.SetTag("carrier.id", carrierId);
        activity?.SetTag("carrier.access_mode", mode.ToString());

        var carrier = await _repository.GetAsync(carrierId, cancellationToken);
        if (carrier == null) throw new KeyNotFoundException($"Carrier {carrierId} not found");

        var sm = new CarrierStateMachine(carrier.CurrentState);
        sm.SetAccessMode(carrier.AccessMode);

        // This might throw if state doesn't allow mode switch
        sm.SetAccessMode(mode);

        carrier.AccessMode = sm.AccessMode;
        carrier.LastUpdated = DateTime.UtcNow;
        
        await _repository.SaveAsync(carrier, cancellationToken);
    }

    /// <summary>
    /// 查詢 Carrier 當前狀態 (用於 Workflow 分支決策)
    /// </summary>
    public async Task<E87State> GetCurrentStateAsync(string carrierId, CancellationToken cancellationToken = default)
    {
        var carrier = await _repository.GetAsync(carrierId, cancellationToken);
        if (carrier == null) throw new KeyNotFoundException($"Carrier {carrierId} not found");
        return carrier.CurrentState;
    }

    /// <summary>
    /// 執行 Carrier Bind 操作 (封裝完整業務邏輯)
    /// 前置條件: Carrier 必須已經 Arrived 且 ID 已讀取
    /// </summary>
    public async Task BindCarrierAsync(string carrierId, CancellationToken cancellationToken = default)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Carrier.Bind");
        activity?.SetTag("carrier.id", carrierId);

        var carrier = await _repository.GetAsync(carrierId, cancellationToken);
        if (carrier == null)
        {
            // Auto-create carrier if not exists (Arrival implied)
            carrier = new Carrier { Id = carrierId };
            _logger.LogInformation("Carrier {CarrierId} auto-created for Bind operation", carrierId);
            activity?.AddEvent(new ActivityEvent("AutoCreatedCarrier"));
        }

        var sm = new CarrierStateMachine(carrier.CurrentState);
        sm.SetAccessMode(carrier.AccessMode);

        // 根據當前狀態決定需要觸發的 Triggers
        // Instantiated -> Arrived -> AtPort -> IdRead -> IdVerification -> Bind
        var triggersToFire = new List<E87Trigger>();

        switch (carrier.CurrentState)
        {
            case E87State.Instantiated:
                triggersToFire.AddRange(new[] { E87Trigger.CarrierArrived, E87Trigger.IdRead, E87Trigger.Bind });
                break;
            case E87State.AtPort:
                triggersToFire.AddRange(new[] { E87Trigger.IdRead, E87Trigger.Bind });
                break;
            case E87State.IdVerification:
                triggersToFire.Add(E87Trigger.Bind);
                break;
            default:
                var ex = new InvalidOperationException($"Cannot Bind Carrier {carrierId} in state {carrier.CurrentState}. Expected: Instantiated, AtPort, or IdVerification.");
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                throw ex;
        }

        foreach (var trigger in triggersToFire)
        {
            if (!sm.CanFire(trigger))
            {
                var ex = new InvalidOperationException($"Cannot fire {trigger} on Carrier {carrierId} in state {sm.CurrentState}");
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                throw ex;
            }
            sm.Fire(trigger);
        }

        carrier.CurrentState = sm.CurrentState;
        carrier.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("Carrier {CarrierId} bound successfully. New state: {State}", carrierId, carrier.CurrentState);
        TelemetryConstants.CarrierArrivedCounter.Add(1, new KeyValuePair<string, object?>("carrier.id", carrierId));
        await _repository.SaveAsync(carrier, cancellationToken);
    }
}
