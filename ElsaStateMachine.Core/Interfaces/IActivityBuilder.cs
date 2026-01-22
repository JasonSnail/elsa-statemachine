using Elsa.Workflows;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Factory interface for creating Activity instances from type names and properties.
/// Used by DynamicWorkflowFactory to instantiate activities from JSON definitions.
/// </summary>
public interface IActivityBuilder
{
    /// <summary>
    /// Creates an Activity instance from its type name and properties dictionary.
    /// </summary>
    /// <param name="activityType">The activity type name (e.g., "WriteLine", "UpdateSemiState")</param>
    /// <param name="props">Properties to configure the activity</param>
    /// <returns>Configured Activity instance</returns>
    IActivity Create(string activityType, Dictionary<string, object>? props);

    /// <summary>
    /// Checks if this factory can create the specified activity type.
    /// </summary>
    bool CanCreate(string activityType);

    /// <summary>
    /// Gets all registered activity type names.
    /// </summary>
    IEnumerable<string> GetRegisteredTypes();
}
