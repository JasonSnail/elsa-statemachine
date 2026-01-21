namespace ElsaStateMachine.Core.Interfaces;

public interface ISemiconductorStateService
{
    void UpdateCarrierState(string carrierId, string state);
    void UpdateJobState(string jobId, string state);
    string GetCarrierState(string carrierId);
}
