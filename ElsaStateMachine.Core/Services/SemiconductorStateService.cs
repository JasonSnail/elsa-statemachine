using ElsaStateMachine.Core.Interfaces;
using System.Collections.Concurrent;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// In-memory service for tracking semiconductor entity states.
/// </summary>
public class SemiconductorStateService : ISemiconductorStateService
{
    private readonly ConcurrentDictionary<string, string> _carrierStates = new();
    private readonly ConcurrentDictionary<string, string> _jobStates = new();
    private readonly ConcurrentDictionary<string, string> _equipmentStates = new();
    private readonly ConcurrentDictionary<string, string> _waferStates = new();

    // Carrier operations
    public void UpdateCarrierState(string carrierId, string state)
    {
        _carrierStates[carrierId] = state;
    }

    public string GetCarrierState(string carrierId)
    {
        return _carrierStates.TryGetValue(carrierId, out var state) ? state : "";
    }

    // Job/Lot operations
    public void UpdateJobState(string jobId, string state)
    {
        _jobStates[jobId] = state;
    }

    public string GetJobState(string jobId)
    {
        return _jobStates.TryGetValue(jobId, out var state) ? state : "";
    }

    // Equipment operations
    public void UpdateEquipmentState(string equipmentId, string state)
    {
        _equipmentStates[equipmentId] = state;
    }

    public string GetEquipmentState(string equipmentId)
    {
        return _equipmentStates.TryGetValue(equipmentId, out var state) ? state : "";
    }

    // Wafer operations
    public void UpdateWaferState(string waferId, string state)
    {
        _waferStates[waferId] = state;
    }

    public string GetWaferState(string waferId)
    {
        return _waferStates.TryGetValue(waferId, out var state) ? state : "";
    }
}
