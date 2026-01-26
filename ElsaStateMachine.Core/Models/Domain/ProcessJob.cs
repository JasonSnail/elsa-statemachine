using ElsaStateMachine.Core.StateMachines.E40_ProcessJob;

namespace ElsaStateMachine.Core.Models.Domain;

public class ProcessJob
{
    public string Id { get; set; } = string.Empty;
    public string ControlJobId { get; set; } = string.Empty; // Parent CJ
    
    // State
    public E40State CurrentState { get; set; } = E40State.Creating;
    
    // Properties (Simplified E40)
    public string RecipeId { get; set; } = string.Empty;
    public List<string> MaterialList { get; set; } = new(); // List of Carrier/Wafer IDs
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
