using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using ElsaStateMachine.Core.StateMachines.E90_Substrate;
using ElsaStateMachine.Core.Telemetry;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ElsaStateMachine.Core.Services.Domain;

public class WaferDomainService
{
    private readonly IWaferRepository _repository;
    private readonly ILogger<WaferDomainService> _logger;

    public WaferDomainService(IWaferRepository repository, ILogger<WaferDomainService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// 建立或取得 Wafer，設定初始位置為 Carrier Slot
    /// </summary>
    /// <summary>
    /// 建立或取得 Wafer，設定初始位置為 Carrier Slot
    /// </summary>
    public async Task<Wafer> CreateOrGetWaferAsync(string id, string carrierId, int slot, CancellationToken cancellationToken = default)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Wafer.CreateOrGet");
        activity?.SetTag("wafer.id", id);
        activity?.SetTag("wafer.carrier_id", carrierId);

        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null)
        {
            var initialLocation = $"{carrierId}:Slot{slot}";
            wafer = new Wafer 
            { 
                Id = id, 
                CarrierId = carrierId,
                SlotNumber = slot,
                CurrentLocation = initialLocation,
                LocationHistory = new List<WaferLocationRecord>
                {
                    new WaferLocationRecord
                    {
                        Timestamp = DateTime.UtcNow,
                        FromLocation = "",
                        ToLocation = initialLocation,
                        Trigger = E90Trigger.TransferIn
                    }
                }
            };
            await _repository.SaveAsync(wafer, cancellationToken);
            _logger.LogInformation("Wafer {WaferId} created at {Location}", id, initialLocation);
            activity?.AddEvent(new ActivityEvent("WaferCreated"));
        }
        return wafer;
    }

    /// <summary>
    /// 更新 Wafer 狀態（不含位置變更）
    /// </summary>
    public async Task UpdateWaferStateAsync(string id, E90Trigger trigger, CancellationToken cancellationToken = default)
    {
        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null) throw new KeyNotFoundException($"Wafer {id} not found");

        var sm = new SubstrateStateMachine(wafer.CurrentState);

        if (!sm.CanFire(trigger))
        {
            throw new InvalidOperationException($"Cannot fire {trigger} on Wafer {id} in state {wafer.CurrentState}");
        }

        sm.Fire(trigger);
        wafer.CurrentState = sm.CurrentState;
        wafer.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("Wafer {WaferId} state: {Old} -> {New} via {Trigger}", id, sm.CurrentState, wafer.CurrentState, trigger);
        await _repository.SaveAsync(wafer, cancellationToken);
    }

    /// <summary>
    /// 轉移 Wafer 到新位置（含狀態變更與歷史記錄）
    /// </summary>
    public async Task TransferWaferAsync(string id, string toLocation, E90Trigger trigger, string? recipe = null, CancellationToken cancellationToken = default)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Wafer.Transfer");
        activity?.SetTag("wafer.id", id);
        activity?.SetTag("wafer.to_location", toLocation);
        activity?.SetTag("wafer.trigger", trigger.ToString());
        if (recipe != null) activity?.SetTag("wafer.recipe", recipe);

        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null) throw new KeyNotFoundException($"Wafer {id} not found");

        var sm = new SubstrateStateMachine(wafer.CurrentState);

        if (!sm.CanFire(trigger))
        {
            var ex = new InvalidOperationException($"Cannot fire {trigger} on Wafer {id} in state {wafer.CurrentState}");
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw ex;
        }

        activity?.SetTag("wafer.location.from", wafer.CurrentLocation);

        // Record location change
        var record = new WaferLocationRecord
        {
            Timestamp = DateTime.UtcNow,
            FromLocation = wafer.CurrentLocation,
            ToLocation = toLocation,
            Trigger = trigger,
            ProcessRecipe = recipe
        };
        wafer.LocationHistory.Add(record);

        // Update location
        wafer.PreviousLocation = wafer.CurrentLocation;
        wafer.CurrentLocation = toLocation;

        // Update state
        sm.Fire(trigger);
        wafer.CurrentState = sm.CurrentState;
        wafer.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("Wafer {WaferId} transferred: {From} -> {To} (State: {State})", 
            id, wafer.PreviousLocation, wafer.CurrentLocation, wafer.CurrentState);
        TelemetryConstants.WaferTransferredCounter.Add(1);
        await _repository.SaveAsync(wafer, cancellationToken);
    }

    /// <summary>
    /// 查詢 Wafer 當前狀態
    /// </summary>
    public async Task<E90State> GetCurrentStateAsync(string id, CancellationToken cancellationToken = default)
    {
        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null) throw new KeyNotFoundException($"Wafer {id} not found");
        return wafer.CurrentState;
    }

    /// <summary>
    /// 查詢 Wafer 當前位置
    /// </summary>
    public async Task<string> GetCurrentLocationAsync(string id, CancellationToken cancellationToken = default)
    {
        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null) throw new KeyNotFoundException($"Wafer {id} not found");
        return wafer.CurrentLocation;
    }

    /// <summary>
    /// 取得 Wafer 完整移動歷史
    /// </summary>
    public async Task<IEnumerable<WaferLocationRecord>> GetLocationHistoryAsync(string id, CancellationToken cancellationToken = default)
    {
        var wafer = await _repository.GetAsync(id, cancellationToken);
        if (wafer == null) throw new KeyNotFoundException($"Wafer {id} not found");
        return wafer.LocationHistory;
    }
}

