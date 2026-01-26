using ElsaStateMachine.Core.StateMachines.E87_Carrier;

namespace ElsaStateMachine.Core.Models.Domain;

public class Carrier
{
    public string Id { get; set; } = string.Empty;
    public E87State CurrentState { get; set; } = E87State.Instantiated;
    public E87AccessMode AccessMode { get; set; } = E87AccessMode.Manual;
    
    // 其他業務屬性
    public string Location { get; set; } = string.Empty;
    public string SlotMap { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
