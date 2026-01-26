using ElsaStateMachine.Core.StateMachines.E90_Substrate;

namespace ElsaStateMachine.Core.Models.Domain;

/// <summary>
/// Wafer (Substrate) tracking model per SEMI E90
/// </summary>
public class Wafer
{
    public string Id { get; set; } = string.Empty;
    public string CarrierId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    
    // E90 State
    public E90State CurrentState { get; set; } = E90State.AtSource;
    
    // Location Tracking
    public int SlotNumber { get; set; }
    public string CurrentLocation { get; set; } = string.Empty;  // e.g., "LP1", "PM1", "Robot1"
    public string PreviousLocation { get; set; } = string.Empty;
    
    // History
    public List<WaferLocationRecord> LocationHistory { get; set; } = new();
    
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Record of wafer location change
/// </summary>
public class WaferLocationRecord
{
    public DateTime Timestamp { get; set; }
    public string FromLocation { get; set; } = string.Empty;
    public string ToLocation { get; set; } = string.Empty;
    public E90Trigger Trigger { get; set; }
    public string? ProcessRecipe { get; set; }  // If processing occurred
}

