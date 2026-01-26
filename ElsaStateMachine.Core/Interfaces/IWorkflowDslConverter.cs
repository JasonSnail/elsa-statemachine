using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Converts custom workflow definitions to Elsa DSL format.
/// Enables integration with Elsa Studio for workflow visualization.
/// </summary>
public interface IWorkflowDslConverter
{
    /// <summary>
    /// Converts a custom WorkflowDefinition to Elsa DSL JSON string.
    /// </summary>
    /// <param name="definition">The custom workflow definition.</param>
    /// <returns>Elsa 3.x compatible JSON string.</returns>
    string ConvertToElsaDsl(WorkflowDefinition definition);

    /// <summary>
    /// Converts a custom WorkflowDefinition to a JSON object for API responses.
    /// </summary>
    /// <param name="definition">The custom workflow definition.</param>
    /// <returns>JSON object representing the Elsa workflow.</returns>
    object ConvertToElsaWorkflowObject(WorkflowDefinition definition);

    /// <summary>
    /// Gets the Elsa activity type name for a custom type name.
    /// </summary>
    /// <param name="customType">Custom activity type (e.g., "UpdateSemiState").</param>
    /// <returns>Elsa activity type (e.g., "Elsa.Sequence").</returns>
    string GetElsaActivityType(string customType);
}
