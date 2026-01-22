using ElsaStateMachine.Core.Interfaces;
using System.Collections.Concurrent;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// In-memory implementation of state audit logger.
/// In production, this would write to SQLite.
/// </summary>
public class StateAuditLogger : IStateAuditLogger
{
    private readonly ConcurrentDictionary<string, StateTransitionRecord> _currentStates = new();
    private readonly ConcurrentBag<StateTransitionRecord> _history = new();
    private int _nextId = 1;

    public Task LogTransitionAsync(
        string entityType,
        string entityId,
        string? fromState,
        string toState,
        string? triggeredBy = null,
        bool isValid = true,
        string? errorMessage = null)
    {
        var record = new StateTransitionRecord
        {
            Id = Interlocked.Increment(ref _nextId),
            Timestamp = DateTime.UtcNow,
            EntityType = entityType,
            EntityId = entityId,
            FromState = fromState,
            ToState = toState,
            TriggeredBy = triggeredBy,
            IsValid = isValid,
            ErrorMessage = errorMessage
        };

        _history.Add(record);

        // Update current state
        var key = $"{entityType}:{entityId}";
        _currentStates.AddOrUpdate(key, record, (_, _) => record);

        // Console output for debugging
        var status = isValid ? "✓" : "✗";
        Console.WriteLine($"[StateAudit] {status} {entityType}:{entityId} | {fromState ?? "(initial)"} → {toState}" +
            (triggeredBy != null ? $" | Triggered by: {triggeredBy}" : "") +
            (errorMessage != null ? $" | Error: {errorMessage}" : ""));

        return Task.CompletedTask;
    }

    public Task<IEnumerable<StateTransitionRecord>> GetHistoryAsync(
        string entityType,
        string entityId,
        DateTime? since = null)
    {
        var query = _history.Where(r =>
            r.EntityType.Equals(entityType, StringComparison.OrdinalIgnoreCase) &&
            r.EntityId.Equals(entityId, StringComparison.OrdinalIgnoreCase));

        if (since.HasValue)
        {
            query = query.Where(r => r.Timestamp >= since.Value);
        }

        return Task.FromResult(query.OrderBy(r => r.Timestamp).AsEnumerable());
    }

    public Task<string?> GetCurrentStateAsync(string entityType, string entityId)
    {
        var key = $"{entityType}:{entityId}";
        if (_currentStates.TryGetValue(key, out var record))
        {
            return Task.FromResult<string?>(record.ToState);
        }
        return Task.FromResult<string?>(null);
    }
}
