using System.Text.Json;
using System.Text.Json.Nodes;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Converts custom workflow definitions to Elsa 3.x DSL format.
/// Enables visualization in Elsa Studio and interoperability with Elsa ecosystem.
/// </summary>
public class WorkflowDslConverter : IWorkflowDslConverter
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // Mapping from custom type names to Elsa type names
    private static readonly Dictionary<string, string> TypeMappings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Sequence"] = "Elsa.Sequence",
        ["Flowchart"] = "Elsa.Flowchart",
        ["WriteLine"] = "Elsa.WriteLine",
        ["UpdateSemiState"] = "ElsaStateMachine.UpdateSemiState",
        ["WaitGemEvent"] = "ElsaStateMachine.WaitGemEvent",
        ["DispatchWorkflow"] = "Elsa.DispatchWorkflow",
        ["Inline"] = "Elsa.Inline",
        ["ForEach"] = "Elsa.ForEach"
    };

    /// <inheritdoc/>
    public string ConvertToElsaDsl(WorkflowDefinition definition)
    {
        var elsaWorkflow = BuildElsaWorkflow(definition);
        return elsaWorkflow.ToJsonString(_jsonOptions);
    }

    /// <inheritdoc/>
    public object ConvertToElsaWorkflowObject(WorkflowDefinition definition)
    {
        var json = ConvertToElsaDsl(definition);
        return JsonSerializer.Deserialize<JsonObject>(json)!;
    }

    /// <inheritdoc/>
    public string GetElsaActivityType(string customType)
    {
        return TypeMappings.TryGetValue(customType, out var elsaType)
            ? elsaType
            : $"Elsa.{customType}";
    }

    #region Private Methods

    private JsonObject BuildElsaWorkflow(WorkflowDefinition definition)
    {
        var workflow = new JsonObject
        {
            ["id"] = $"{definition.WorkflowId}-v1",
            ["definitionId"] = definition.WorkflowId,
            ["name"] = definition.WorkflowId,
            ["description"] = $"SEMI {definition.SemiStandard ?? "Custom"} Workflow",
            ["isLatest"] = true,
            ["isPublished"] = true,
            ["version"] = 1
        };

        // Build root activity based on workflow type
        if (definition.States?.Count > 0)
        {
            workflow["root"] = BuildStateMachineRoot(definition);
        }
        else
        {
            workflow["root"] = BuildFlowchartRoot(definition);
        }

        // Add custom properties as metadata
        if (!string.IsNullOrEmpty(definition.SemiStandard))
        {
            workflow["customProperties"] = new JsonObject
            {
                ["semiStandard"] = definition.SemiStandard,
                ["workflowType"] = definition.Type,
                ["correlationKey"] = definition.CorrelationKey
            };
        }

        return workflow;
    }

    private JsonObject BuildFlowchartRoot(WorkflowDefinition definition)
    {
        var flowchart = new JsonObject
        {
            ["id"] = "Flowchart1",
            ["type"] = "Elsa.Flowchart",
            ["activities"] = BuildActivitiesFromNodes(definition.Nodes),
            ["connections"] = BuildConnectionsFromEdges(definition.Edges)
        };

        // Set start activity (first node)
        if (definition.Nodes.Count > 0)
        {
            flowchart["start"] = definition.Nodes[0].Id;
        }

        return flowchart;
    }

    private JsonObject BuildStateMachineRoot(WorkflowDefinition definition)
    {
        // For StateMachine, we wrap states in a Flowchart with state-like behavior
        var activities = new JsonArray();
        var connections = new JsonArray();
        int index = 1;

        foreach (var state in definition.States!)
        {
            // Each state becomes a Sequence activity
            var stateActivity = BuildStateAsSequence(state, ref index);
            activities.Add(stateActivity);
        }

        // Build connections from transitions
        if (definition.Transitions != null)
        {
            foreach (var transition in definition.Transitions)
            {
                if (transition.From == "*")
                {
                    // Wildcard: connect from all states except target
                    foreach (var state in definition.States)
                    {
                        if (state.Name != transition.To)
                        {
                            connections.Add(BuildConnection(state.Name, transition.To, transition.Trigger));
                        }
                    }
                }
                else
                {
                    connections.Add(BuildConnection(transition.From, transition.To, transition.Trigger));
                }
            }
        }

        return new JsonObject
        {
            ["id"] = "StateMachine1",
            ["type"] = "Elsa.Flowchart",
            ["activities"] = activities,
            ["connections"] = connections,
            ["start"] = definition.States.FirstOrDefault()?.Name
        };
    }

    private JsonObject BuildStateAsSequence(StateDefinition state, ref int index)
    {
        var activities = new JsonArray();

        // Add OnEntry activities
        if (state.OnEntry != null)
        {
            foreach (var activity in state.OnEntry)
            {
                activities.Add(BuildActivityFromDefinition(activity, $"{state.Name}_Entry_{index++}"));
            }
        }

        return new JsonObject
        {
            ["id"] = state.Name,
            ["type"] = "Elsa.Sequence",
            ["name"] = state.Name,
            ["activities"] = activities,
            ["metadata"] = new JsonObject
            {
                ["isState"] = true,
                ["allowedTransitions"] = state.AllowedTransitions != null 
                    ? JsonSerializer.SerializeToNode(state.AllowedTransitions) 
                    : new JsonArray()
            }
        };
    }

    private JsonArray BuildActivitiesFromNodes(List<NodeDefinition> nodes)
    {
        var activities = new JsonArray();
        int index = 1;

        foreach (var node in nodes)
        {
            activities.Add(BuildActivityFromNode(node, ref index));
        }

        return activities;
    }

    private JsonObject BuildActivityFromNode(NodeDefinition node, ref int index)
    {
        var activity = new JsonObject
        {
            ["id"] = node.Id,
            ["type"] = GetElsaActivityType(node.Type)
        };

        // Convert properties
        if (node.Props != null)
        {
            foreach (var (key, value) in node.Props)
            {
                activity[ToCamelCase(key)] = ConvertPropertyToElsaFormat(key, value);
            }
        }

        // Handle nested activities (for Sequence, etc.)
        if (node.Activities != null && node.Activities.Count > 0)
        {
            var nestedActivities = new JsonArray();
            foreach (var childActivity in node.Activities)
            {
                nestedActivities.Add(BuildActivityFromDefinition(childActivity, $"{node.Id}_{index++}"));
            }
            activity["activities"] = nestedActivities;
        }

        return activity;
    }

    private JsonObject BuildActivityFromDefinition(ActivityDefinition activityDef, string generatedId)
    {
        var activity = new JsonObject
        {
            ["id"] = generatedId,
            ["type"] = GetElsaActivityType(activityDef.Type)
        };

        if (activityDef.Props != null)
        {
            foreach (var (key, value) in activityDef.Props)
            {
                activity[ToCamelCase(key)] = ConvertPropertyToElsaFormat(key, value);
            }
        }

        return activity;
    }

    private JsonArray BuildConnectionsFromEdges(List<EdgeDefinition> edges)
    {
        var connections = new JsonArray();

        foreach (var edge in edges)
        {
            var connection = new JsonObject
            {
                ["source"] = new JsonObject
                {
                    ["activity"] = edge.From,
                    ["port"] = "Done"
                },
                ["target"] = new JsonObject
                {
                    ["activity"] = edge.To,
                    ["port"] = "In"
                }
            };

            // Add condition if present
            if (!string.IsNullOrEmpty(edge.Condition))
            {
                connection["condition"] = new JsonObject
                {
                    ["type"] = "JavaScript",
                    ["expression"] = edge.Condition
                };
            }

            connections.Add(connection);
        }

        return connections;
    }

    private JsonObject BuildConnection(string from, string to, TriggerDefinition? trigger)
    {
        var connection = new JsonObject
        {
            ["source"] = new JsonObject
            {
                ["activity"] = from,
                ["port"] = "Done"
            },
            ["target"] = new JsonObject
            {
                ["activity"] = to,
                ["port"] = "In"
            }
        };

        if (trigger != null)
        {
            connection["metadata"] = new JsonObject
            {
                ["triggerType"] = trigger.Type,
                ["triggerName"] = trigger.Name
            };
        }

        return connection;
    }

    private static JsonNode? ConvertPropertyToElsaFormat(string key, object value)
    {
        // Convert to Elsa's Input format for certain properties
        if (key.Equals("Text", StringComparison.OrdinalIgnoreCase) ||
            key.Equals("State", StringComparison.OrdinalIgnoreCase))
        {
            return new JsonObject
            {
                ["typeName"] = "String",
                ["expression"] = new JsonObject
                {
                    ["type"] = "Literal",
                    ["value"] = value?.ToString()
                }
            };
        }

        // Simple value conversion
        return value switch
        {
            string s => JsonValue.Create(s),
            int i => JsonValue.Create(i),
            long l => JsonValue.Create(l),
            double d => JsonValue.Create(d),
            bool b => JsonValue.Create(b),
            JsonElement je => JsonNode.Parse(je.GetRawText()),
            _ => JsonValue.Create(value?.ToString())
        };
    }

    private static string ToCamelCase(string str)
    {
        if (string.IsNullOrEmpty(str) || char.IsLower(str[0]))
            return str;
        return char.ToLowerInvariant(str[0]) + str[1..];
    }

    #endregion
}
