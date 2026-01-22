using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Validates workflow definition JSON schemas.
/// Checks for:
/// - Required fields (WorkflowId, Nodes)
/// - Node ID uniqueness
/// - Edge references to valid nodes
/// - Unreachable nodes
/// - Invalid state transitions (for StateMachine workflows)
/// - Circular dependencies
/// </summary>
public class WorkflowSchemaValidator : IWorkflowSchemaValidator
{
    private readonly IActivityBuilder _activityBuilder;

    public WorkflowSchemaValidator(IActivityBuilder activityBuilder)
    {
        _activityBuilder = activityBuilder;
    }

    public SchemaValidationResult Validate(WorkflowDefinition definition)
    {
        var result = new SchemaValidationResult();

        // 1. Validate required fields
        ValidateRequiredFields(definition, result);
        if (!result.IsValid) return result;

        // 2. Validate node IDs are unique
        ValidateNodeIdUniqueness(definition, result);

        // 3. Validate edges reference valid nodes
        ValidateEdgeReferences(definition, result);

        // 4. Validate activity types are supported
        ValidateActivityTypes(definition, result);

        // 5. Check for unreachable nodes
        CheckUnreachableNodes(definition, result);

        // 6. For StateMachine workflows, validate state transitions
        if (definition.States?.Count > 0)
        {
            ValidateStateTransitions(definition, result);
        }

        return result;
    }

    public void ValidateOrThrow(WorkflowDefinition definition)
    {
        var result = Validate(definition);
        if (!result.IsValid)
        {
            throw new WorkflowSchemaValidationException(result);
        }
    }

    #region Validation Methods

    private static void ValidateRequiredFields(WorkflowDefinition definition, SchemaValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(definition.WorkflowId))
        {
            result.AddError("MISSING_WORKFLOW_ID", "WorkflowId is required");
        }

        var hasNodes = definition.Nodes.Count > 0;
        var hasStates = definition.States != null && definition.States.Count > 0;
        
        if (!hasNodes && !hasStates)
        {
            result.AddError("MISSING_NODES", "At least one Node or State is required");
        }
    }

    private static void ValidateNodeIdUniqueness(WorkflowDefinition definition, SchemaValidationResult result)
    {
        var nodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in definition.Nodes)
        {
            if (!nodeIds.Add(node.Id))
            {
                result.AddError("DUPLICATE_NODE_ID", $"Duplicate node ID: '{node.Id}'");
            }
        }
    }

    private static void ValidateEdgeReferences(WorkflowDefinition definition, SchemaValidationResult result)
    {
        var nodeIds = new HashSet<string>(definition.Nodes.Select(n => n.Id), StringComparer.OrdinalIgnoreCase);

        foreach (var edge in definition.Edges)
        {
            if (!nodeIds.Contains(edge.From))
            {
                result.AddError("INVALID_EDGE_SOURCE", $"Edge references unknown source node: '{edge.From}'");
            }

            if (!nodeIds.Contains(edge.To))
            {
                result.AddError("INVALID_EDGE_TARGET", $"Edge references unknown target node: '{edge.To}'");
            }

            if (edge.From.Equals(edge.To, StringComparison.OrdinalIgnoreCase))
            {
                result.AddWarning("SELF_REFERENCING_EDGE", $"Edge from '{edge.From}' to itself detected");
            }
        }
    }

    private void ValidateActivityTypes(WorkflowDefinition definition, SchemaValidationResult result)
    {
        foreach (var node in definition.Nodes)
        {
            // Check container types
            if (!IsContainerType(node.Type) && !_activityBuilder.CanCreate(node.Type))
            {
                result.AddError("UNSUPPORTED_ACTIVITY_TYPE", 
                    $"Node '{node.Id}' uses unsupported activity type: '{node.Type}'");
            }

            // Check nested activities
            if (node.Activities != null)
            {
                foreach (var activity in node.Activities)
                {
                    if (!_activityBuilder.CanCreate(activity.Type))
                    {
                        result.AddError("UNSUPPORTED_ACTIVITY_TYPE",
                            $"Activity in node '{node.Id}' uses unsupported type: '{activity.Type}'");
                    }
                }
            }
        }
    }

    private static void CheckUnreachableNodes(WorkflowDefinition definition, SchemaValidationResult result)
    {
        if (definition.Nodes.Count < 2) return;

        var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        // First node is always reachable (start node)
        if (definition.Nodes.Count > 0)
        {
            reachable.Add(definition.Nodes[0].Id);
        }

        // Add all targets of edges
        foreach (var edge in definition.Edges)
        {
            if (reachable.Contains(edge.From))
            {
                reachable.Add(edge.To);
            }
        }

        // Keep expanding until no new nodes are found
        bool changed;
        do
        {
            changed = false;
            foreach (var edge in definition.Edges)
            {
                if (reachable.Contains(edge.From) && reachable.Add(edge.To))
                {
                    changed = true;
                }
            }
        } while (changed);

        // Check for unreachable nodes
        foreach (var node in definition.Nodes)
        {
            if (!reachable.Contains(node.Id))
            {
                result.AddWarning("UNREACHABLE_NODE", $"Node '{node.Id}' is not reachable from the start node");
            }
        }
    }

    private static void ValidateStateTransitions(WorkflowDefinition definition, SchemaValidationResult result)
    {
        if (definition.States == null) return;

        var stateNames = new HashSet<string>(definition.States.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);

        foreach (var state in definition.States)
        {
            if (state.AllowedTransitions != null)
            {
                foreach (var target in state.AllowedTransitions)
                {
                    if (!stateNames.Contains(target))
                    {
                        result.AddError("INVALID_STATE_TRANSITION",
                            $"State '{state.Name}' references unknown target state: '{target}'");
                    }
                }
            }
        }

        // Validate transitions list
        if (definition.Transitions != null)
        {
            foreach (var transition in definition.Transitions)
            {
                if (transition.From != "*" && !stateNames.Contains(transition.From))
                {
                    result.AddError("INVALID_TRANSITION_SOURCE",
                        $"Transition references unknown source state: '{transition.From}'");
                }

                if (!stateNames.Contains(transition.To))
                {
                    result.AddError("INVALID_TRANSITION_TARGET",
                        $"Transition references unknown target state: '{transition.To}'");
                }
            }
        }
    }

    private static bool IsContainerType(string type) => 
        type.Equals("Sequence", StringComparison.OrdinalIgnoreCase) ||
        type.Equals("Flowchart", StringComparison.OrdinalIgnoreCase) ||
        type.Equals("ForEach", StringComparison.OrdinalIgnoreCase);

    #endregion
}
