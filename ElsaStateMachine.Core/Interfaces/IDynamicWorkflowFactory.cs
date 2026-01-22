using Elsa.Workflows;
using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Factory interface for dynamically building workflows from JSON definitions.
/// </summary>
public interface IDynamicWorkflowFactory
{
    /// <summary>
    /// Builds an IWorkflow from a JSON string.
    /// </summary>
    /// <param name="jsonContent">JSON content defining the workflow</param>
    /// <returns>Constructed workflow instance</returns>
    IWorkflow BuildFromJson(string jsonContent);

    /// <summary>
    /// Parses a JSON string into a WorkflowDefinition object.
    /// </summary>
    /// <param name="jsonContent">JSON content to parse</param>
    /// <returns>Parsed workflow definition</returns>
    WorkflowDefinition ParseDefinition(string jsonContent);

    /// <summary>
    /// Builds an IWorkflow from a WorkflowDefinition object.
    /// </summary>
    /// <param name="definition">Workflow definition</param>
    /// <returns>Constructed workflow instance</returns>
    IWorkflow BuildFromDefinition(WorkflowDefinition definition);

    /// <summary>
    /// Loads a workflow definition from a JSON file.
    /// </summary>
    /// <param name="filePath">Path to the JSON file</param>
    /// <returns>Constructed workflow instance</returns>
    Task<IWorkflow> LoadFromFileAsync(string filePath);
}
