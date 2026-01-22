namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Service for tracking semiconductor entity states.
/// Supports Equipment, Carrier, Lot/Job, and Wafer entities.
/// </summary>
public interface ISemiconductorStateService
{
    // Carrier operations
    void UpdateCarrierState(string carrierId, string state);
    string GetCarrierState(string carrierId);
    
    // Job/Lot operations
    void UpdateJobState(string jobId, string state);
    string GetJobState(string jobId);
    
    // Equipment operations
    void UpdateEquipmentState(string equipmentId, string state);
    string GetEquipmentState(string equipmentId);
    
    // Wafer operations
    void UpdateWaferState(string waferId, string state);
    string GetWaferState(string waferId);
}
