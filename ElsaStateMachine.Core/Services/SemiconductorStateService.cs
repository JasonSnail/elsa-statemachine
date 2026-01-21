using ElsaStateMachine.Core.Interfaces;
using System.Collections.Concurrent;

namespace ElsaStateMachine.Core.Services;

public class SemiconductorStateService : ISemiconductorStateService
{
    private readonly ConcurrentDictionary<string, string> _carrierStates = new();
    private readonly ConcurrentDictionary<string, string> _jobStates = new();

    public void UpdateCarrierState(string carrierId, string state)
    {
        _carrierStates[carrierId] = state;
    }

    public void UpdateJobState(string jobId, string state)
    {
        _jobStates[jobId] = state;
    }

    public string GetCarrierState(string carrierId)
    {
        return _carrierStates.TryGetValue(carrierId, out var state) ? state : "Unknown";
    }
}
