namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Service facade interface for accessing legacy global state and logic.
/// Allows C# workflows to interact with VB.NET legacy modules safely.
/// </summary>
public interface ILegacyService
{
    /// <summary>
    /// Checks if the machine is in a valid state to start production.
    /// maps to legacy checks (e.g., initialized, no alarms).
    /// </summary>
    bool CheckMachineStatusForStart();

    /// <summary>
    /// Increments the daily production count for a specific lot.
    /// Handles locking and legacy variable updates.
    /// </summary>
    void IncrementProductionCount(string lotId);

    /// <summary>
    /// Updates recipe parameters in the legacy system.
    /// </summary>
    void UpdateRecipeParameters(string recipeName);
}
