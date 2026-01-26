using ElsaStateMachine.Core.StateMachines.E94_ControlJob;

namespace ElsaStateMachine.Core.Models.Domain;

public class ControlJob
{
    public string Id { get; set; } = string.Empty;
    
    // State
    public E94State CurrentState { get; set; } = E94State.Queued;
    
    // Relationships
    public List<string> ProcessJobIds { get; set; } = new(); // Child PJs
    
    // Properties
    public string CarrierId { get; set; } = string.Empty; // Associated Carrier
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
