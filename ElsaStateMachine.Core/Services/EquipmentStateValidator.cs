using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Validates equipment state transitions according to SEMI E9 standard.
/// Ensures only legal state transitions are allowed.
/// </summary>
public class EquipmentStateValidator : IEquipmentStateValidator
{
    // SEMI E9 Equipment State Transition Rules
    private static readonly Dictionary<string, HashSet<string>> EquipmentTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["OFFLINE"] = ["ATTEMPT_ONLINE"],
        ["ATTEMPT_ONLINE"] = ["IDLE", "OFFLINE"],
        ["IDLE"] = ["EXECUTING", "ALARM", "OFFLINE"],
        ["EXECUTING"] = ["IDLE", "ALARM"],
        ["ALARM"] = ["IDLE"]
    };

    // SEMI E87 Carrier State Transition Rules
    private static readonly Dictionary<string, HashSet<string>> CarrierTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["OUT_OF_SERVICE"] = ["IN_SERVICE"],
        ["IN_SERVICE"] = ["TRANSFER_READY", "OUT_OF_SERVICE"],
        ["TRANSFER_READY"] = ["OUT_OF_SERVICE"],
        ["ReadyToLoad"] = ["InService"],
        ["InService"] = ["TransferReady", "UnloadReq"],
        ["TransferReady"] = ["ReadyToLoad"],
        ["UnloadReq"] = ["ReadyToLoad"]
    };

    // SEMI E40 Lot/Job State Transition Rules
    private static readonly Dictionary<string, HashSet<string>> LotTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["QUEUED"] = ["PROCESSING", "ABORTED"],
        ["PROCESSING"] = ["PAUSED", "COMPLETED", "ABORTED"],
        ["PAUSED"] = ["PROCESSING", "ABORTED"],
        ["COMPLETED"] = [],
        ["ABORTED"] = []
    };

    // Wafer State Transition Rules
    private static readonly Dictionary<string, HashSet<string>> WaferTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["READY"] = ["PROCESSING", "SKIPPED"],
        ["PROCESSING"] = ["PROCESSED", "ABORTED"],
        ["PROCESSED"] = [],
        ["SKIPPED"] = [],
        ["ABORTED"] = []
    };

    private readonly Dictionary<string, Dictionary<string, HashSet<string>>> _allTransitions;

    public EquipmentStateValidator()
    {
        _allTransitions = new Dictionary<string, Dictionary<string, HashSet<string>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Equipment"] = EquipmentTransitions,
            ["Carrier"] = CarrierTransitions,
            ["Lot"] = LotTransitions,
            ["Job"] = LotTransitions,  // Alias
            ["Wafer"] = WaferTransitions
        };
    }

    public bool IsTransitionAllowed(string fromState, string toState)
    {
        // Default to Equipment type for backwards compatibility
        return IsTransitionAllowed("Equipment", fromState, toState);
    }

    public bool IsTransitionAllowed(string entityType, string fromState, string toState)
    {
        // Initial state (null/empty) can transition to any state
        if (string.IsNullOrEmpty(fromState))
            return true;

        // Same state is always allowed
        if (string.Equals(fromState, toState, StringComparison.OrdinalIgnoreCase))
            return true;

        // Get the transition table for this entity type
        if (!_allTransitions.TryGetValue(entityType, out var transitions))
        {
            // Unknown entity type - allow all transitions (log warning in production)
            Console.WriteLine($"[StateValidator] Warning: Unknown entity type '{entityType}', allowing transition");
            return true;
        }

        // Check if from state exists in the table
        if (!transitions.TryGetValue(fromState, out var allowedTargets))
        {
            // Unknown from state - allow transition (might be a custom state)
            Console.WriteLine($"[StateValidator] Warning: Unknown state '{fromState}' for {entityType}, allowing transition");
            return true;
        }

        // Check if the target state is in the allowed list
        return allowedTargets.Contains(toState);
    }

    public void ThrowIfInvalid(string entityType, string fromState, string toState)
    {
        if (!IsTransitionAllowed(entityType, fromState, toState))
        {
            throw new InvalidStateTransitionException(entityType, fromState, toState);
        }
    }

    public IEnumerable<string> GetAllowedTransitions(string entityType, string state)
    {
        if (string.IsNullOrEmpty(state))
        {
            // Initial state - return all possible initial states for this entity
            return GetInitialStates(entityType);
        }

        if (!_allTransitions.TryGetValue(entityType, out var transitions))
        {
            return Enumerable.Empty<string>();
        }

        if (!transitions.TryGetValue(state, out var allowedTargets))
        {
            return Enumerable.Empty<string>();
        }

        return allowedTargets;
    }

    private static IEnumerable<string> GetInitialStates(string entityType)
    {
        return entityType.ToLower() switch
        {
            "equipment" => ["OFFLINE"],
            "carrier" => ["OUT_OF_SERVICE", "ReadyToLoad"],
            "lot" or "job" => ["QUEUED"],
            "wafer" => ["READY"],
            _ => Enumerable.Empty<string>()
        };
    }
}
