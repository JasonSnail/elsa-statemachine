namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Interface for logging state transitions for audit trail.
/// Records all state changes for compliance and debugging.
/// </summary>
public interface IStateAuditLogger
{
    /// <summary>
    /// Logs a state transition event.
    /// </summary>
    /// <param name="entityType">Entity type (Equipment, Carrier, Lot, Wafer)</param>
    /// <param name="entityId">Entity identifier</param>
    /// <param name="fromState">Previous state (null for initial)</param>
    /// <param name="toState">New state</param>
    /// <param name="triggeredBy">What triggered this transition (CEID:SignalName)</param>
    /// <param name="isValid">Whether the transition was valid</param>
    /// <param name="errorMessage">Error message if invalid</param>
    Task LogTransitionAsync(
        string entityType,
        string entityId,
        string? fromState,
        string toState,
        string? triggeredBy = null,
        bool isValid = true,
        string? errorMessage = null);

    /// <summary>
    /// Gets the state transition history for an entity.
    /// </summary>
    Task<IEnumerable<StateTransitionRecord>> GetHistoryAsync(
        string entityType,
        string entityId,
        DateTime? since = null);

    /// <summary>
    /// Gets the current state of an entity.
    /// </summary>
    Task<string?> GetCurrentStateAsync(string entityType, string entityId);
}

/// <summary>
/// Represents a state transition record for audit logging.
/// </summary>
public class StateTransitionRecord
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public required string EntityType { get; set; }
    public required string EntityId { get; set; }
    public string? FromState { get; set; }
    public required string ToState { get; set; }
    public string? TriggeredBy { get; set; }
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
}
