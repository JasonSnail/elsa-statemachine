namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Interface for validating SEMI E9 equipment state transitions.
/// Ensures only legal state transitions are allowed according to SEMI E9 standard.
/// </summary>
public interface IEquipmentStateValidator
{
    /// <summary>
    /// Checks if a state transition is allowed according to SEMI E9 rules.
    /// </summary>
    /// <param name="fromState">Current state</param>
    /// <param name="toState">Target state</param>
    /// <returns>True if transition is allowed, false otherwise</returns>
    bool IsTransitionAllowed(string fromState, string toState);

    /// <summary>
    /// Validates transitions for a specific entity type.
    /// </summary>
    /// <param name="entityType">Entity type (Equipment, Carrier, Lot, Wafer)</param>
    /// <param name="fromState">Current state</param>
    /// <param name="toState">Target state</param>
    /// <returns>True if transition is allowed</returns>
    bool IsTransitionAllowed(string entityType, string fromState, string toState);

    /// <summary>
    /// Throws an exception if the transition is not allowed.
    /// </summary>
    /// <param name="entityType">Entity type</param>
    /// <param name="fromState">Current state</param>
    /// <param name="toState">Target state</param>
    /// <exception cref="InvalidStateTransitionException">Thrown when transition is illegal</exception>
    void ThrowIfInvalid(string entityType, string fromState, string toState);

    /// <summary>
    /// Gets all allowed transitions from a given state.
    /// </summary>
    /// <param name="entityType">Entity type</param>
    /// <param name="state">Current state</param>
    /// <returns>List of allowed target states</returns>
    IEnumerable<string> GetAllowedTransitions(string entityType, string state);
}

/// <summary>
/// Exception thrown when an illegal state transition is attempted.
/// </summary>
public class InvalidStateTransitionException : Exception
{
    public string EntityType { get; }
    public string FromState { get; }
    public string ToState { get; }

    public InvalidStateTransitionException(string entityType, string fromState, string toState)
        : base($"Invalid state transition for {entityType}: cannot transition from '{fromState}' to '{toState}'")
    {
        EntityType = entityType;
        FromState = fromState;
        ToState = toState;
    }
}
