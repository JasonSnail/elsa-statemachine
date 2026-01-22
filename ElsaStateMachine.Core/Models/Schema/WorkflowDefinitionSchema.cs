using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElsaStateMachine.Core.Models.Schema;

/// <summary>
/// Root structure for a JSON workflow definition.
/// Supports both Flowchart and StateMachine workflow types.
/// </summary>
public class WorkflowDefinition
{
    /// <summary>Unique identifier for the workflow (e.g., "FoupWorkflow")</summary>
    [JsonPropertyName("WorkflowId")]
    public required string WorkflowId { get; set; }

    /// <summary>Workflow type: "PerInstance" for each carrier/lot, "Singleton" for equipment-level</summary>
    [JsonPropertyName("Type")]
    public string Type { get; set; } = "PerInstance";

    /// <summary>SEMI standard this workflow implements (E9, E87, E40)</summary>
    [JsonPropertyName("SEMI_Standard")]
    public string? SemiStandard { get; set; }

    /// <summary>Key used for correlation (e.g., "CarrierID", "LotID")</summary>
    [JsonPropertyName("CorrelationKey")]
    public string? CorrelationKey { get; set; }

    /// <summary>List of activity nodes in the workflow</summary>
    [JsonPropertyName("Nodes")]
    public List<NodeDefinition> Nodes { get; set; } = new();

    /// <summary>List of connections between nodes</summary>
    [JsonPropertyName("Edges")]
    public List<EdgeDefinition> Edges { get; set; } = new();

    /// <summary>For StateMachine workflows: state definitions</summary>
    [JsonPropertyName("States")]
    public List<StateDefinition>? States { get; set; }

    /// <summary>For StateMachine workflows: transition definitions</summary>
    [JsonPropertyName("Transitions")]
    public List<TransitionDefinition>? Transitions { get; set; }
}

/// <summary>
/// Represents an activity node in the workflow.
/// </summary>
public class NodeDefinition
{
    /// <summary>Unique node identifier within the workflow</summary>
    [JsonPropertyName("Id")]
    public required string Id { get; set; }

    /// <summary>Activity type (e.g., "Sequence", "UpdateSemiState", "WaitGemEvent")</summary>
    [JsonPropertyName("Type")]
    public required string Type { get; set; }

    /// <summary>Activity-specific properties</summary>
    [JsonPropertyName("Props")]
    public Dictionary<string, object>? Props { get; set; }

    /// <summary>Child activities (for container types like Sequence)</summary>
    [JsonPropertyName("Activities")]
    public List<ActivityDefinition>? Activities { get; set; }
}

/// <summary>
/// Represents a single activity within a container node.
/// </summary>
public class ActivityDefinition
{
    /// <summary>Activity type</summary>
    [JsonPropertyName("Type")]
    public required string Type { get; set; }

    /// <summary>Activity-specific properties</summary>
    [JsonPropertyName("Props")]
    public Dictionary<string, object>? Props { get; set; }
}

/// <summary>
/// Represents a connection between two nodes.
/// </summary>
public class EdgeDefinition
{
    /// <summary>Source node ID</summary>
    [JsonPropertyName("From")]
    public required string From { get; set; }

    /// <summary>Target node ID</summary>
    [JsonPropertyName("To")]
    public required string To { get; set; }

    /// <summary>Optional condition for this edge (JavaScript expression)</summary>
    [JsonPropertyName("Condition")]
    public string? Condition { get; set; }
}

/// <summary>
/// Represents a state in a StateMachine workflow (SEMI E9).
/// </summary>
public class StateDefinition
{
    /// <summary>State name (e.g., "IDLE", "EXECUTING", "ALARM")</summary>
    [JsonPropertyName("Name")]
    public required string Name { get; set; }

    /// <summary>Activities to execute when entering this state</summary>
    [JsonPropertyName("OnEntry")]
    public List<ActivityDefinition>? OnEntry { get; set; }

    /// <summary>Activities to execute when exiting this state</summary>
    [JsonPropertyName("OnExit")]
    public List<ActivityDefinition>? OnExit { get; set; }

    /// <summary>List of states that can be transitioned to from this state</summary>
    [JsonPropertyName("AllowedTransitions")]
    public List<string>? AllowedTransitions { get; set; }
}

/// <summary>
/// Represents a state transition in a StateMachine workflow.
/// </summary>
public class TransitionDefinition
{
    /// <summary>Source state (use "*" for any state)</summary>
    [JsonPropertyName("From")]
    public required string From { get; set; }

    /// <summary>Target state</summary>
    [JsonPropertyName("To")]
    public required string To { get; set; }

    /// <summary>Trigger that causes this transition</summary>
    [JsonPropertyName("Trigger")]
    public TriggerDefinition? Trigger { get; set; }
}

/// <summary>
/// Represents a trigger for a state transition.
/// </summary>
public class TriggerDefinition
{
    /// <summary>Trigger type (e.g., "Signal")</summary>
    [JsonPropertyName("Type")]
    public required string Type { get; set; }

    /// <summary>Signal name that triggers this transition</summary>
    [JsonPropertyName("Name")]
    public required string Name { get; set; }
}
