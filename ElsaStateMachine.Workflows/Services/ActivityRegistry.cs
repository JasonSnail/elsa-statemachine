using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Runtime.Activities;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Workflows.Activities;

namespace ElsaStateMachine.Workflows.Services;

/// <summary>
/// Registry for creating Activity instances from type names.
/// Used by DynamicWorkflowFactory to instantiate activities from JSON definitions.
/// </summary>
public class ActivityRegistry : IActivityBuilder
{
    private readonly Dictionary<string, Func<Dictionary<string, object>?, IActivity>> _factories;

    public ActivityRegistry()
    {
        _factories = new Dictionary<string, Func<Dictionary<string, object>?, IActivity>>(StringComparer.OrdinalIgnoreCase)
        {
            ["WriteLine"] = CreateWriteLine,
            ["UpdateSemiState"] = CreateUpdateSemiState,
            ["WaitGemEvent"] = CreateWaitGemEvent,
            ["DispatchWorkflow"] = CreateDispatchWorkflow,
            ["Sequence"] = CreateSequence,
            ["Inline"] = CreateInline
        };
    }

    public IActivity Create(string activityType, Dictionary<string, object>? props)
    {
        if (!_factories.TryGetValue(activityType, out var factory))
        {
            throw new NotSupportedException($"Activity type '{activityType}' is not registered. " +
                $"Available types: {string.Join(", ", _factories.Keys)}");
        }

        return factory(props);
    }

    public bool CanCreate(string activityType) => _factories.ContainsKey(activityType);

    public IEnumerable<string> GetRegisteredTypes() => _factories.Keys;

    #region Factory Methods

    private static IActivity CreateWriteLine(Dictionary<string, object>? props)
    {
        var text = GetPropString(props, "Text", "");
        return new WriteLine(text);
    }

    private static IActivity CreateUpdateSemiState(Dictionary<string, object>? props)
    {
        var entityType = GetPropString(props, "EntityType", "Carrier");
        var entityId = GetPropString(props, "EntityId", "");
        var state = GetPropString(props, "State", "");

        return new UpdateSemiState
        {
            EntityType = new(entityType),
            EntityId = new(entityId),
            State = new(state)
        };
    }

    private static IActivity CreateWaitGemEvent(Dictionary<string, object>? props)
    {
        var signal = GetPropString(props, "Signal", "");
        var correlationId = GetPropString(props, "CorrelationId", null);

        var activity = new WaitGemEvent
        {
            SignalName = new(signal)
        };

        if (!string.IsNullOrEmpty(correlationId))
        {
            activity.CorrelationId = new(correlationId);
        }

        return activity;
    }

    private static IActivity CreateDispatchWorkflow(Dictionary<string, object>? props)
    {
        var workflowId = GetPropString(props, "WorkflowDefinitionId", "");

        var activity = new DispatchWorkflow
        {
            WorkflowDefinitionId = new(workflowId)
        };

        // Handle Input dictionary if provided
        if (props?.TryGetValue("Input", out var inputObj) == true && inputObj is Dictionary<string, object> inputs)
        {
            activity.Input = new(inputs);
        }

        return activity;
    }

    private static IActivity CreateSequence(Dictionary<string, object>? props)
    {
        // Sequence is a container - child activities are added separately by the factory
        return new Sequence();
    }

    private static IActivity CreateInline(Dictionary<string, object>? props)
    {
        // Inline is for code execution - returns a simple no-op for now
        return new Inline(_ => { });
    }

    #endregion

    #region Helper Methods

    private static string GetPropString(Dictionary<string, object>? props, string key, string? defaultValue)
    {
        if (props?.TryGetValue(key, out var value) == true)
        {
            return value?.ToString() ?? defaultValue ?? "";
        }
        return defaultValue ?? "";
    }

    private static int GetPropInt(Dictionary<string, object>? props, string key, int defaultValue)
    {
        if (props?.TryGetValue(key, out var value) == true)
        {
            if (value is int intVal) return intVal;
            if (int.TryParse(value?.ToString(), out var parsed)) return parsed;
        }
        return defaultValue;
    }

    #endregion
}
