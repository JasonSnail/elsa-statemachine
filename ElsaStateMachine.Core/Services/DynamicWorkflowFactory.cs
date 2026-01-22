using System.Text.Json;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.Flowchart.Activities;
using Elsa.Workflows.Activities.Flowchart.Models;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Dynamically builds Elsa workflows from JSON definitions.
/// Supports both Flowchart and StateMachine workflow types.
/// </summary>
public class DynamicWorkflowFactory : IDynamicWorkflowFactory
{
    private readonly IActivityBuilder _activityBuilder;
    private readonly JsonSerializerOptions _jsonOptions;

    public DynamicWorkflowFactory(IActivityBuilder activityBuilder)
    {
        _activityBuilder = activityBuilder;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
    }

    public IWorkflow BuildFromJson(string jsonContent)
    {
        var definition = ParseDefinition(jsonContent);
        return BuildFromDefinition(definition);
    }

    public WorkflowDefinition ParseDefinition(string jsonContent)
    {
        var definition = JsonSerializer.Deserialize<WorkflowDefinition>(jsonContent, _jsonOptions);
        if (definition == null)
        {
            throw new InvalidOperationException("Failed to parse workflow definition from JSON.");
        }
        return definition;
    }

    public IWorkflow BuildFromDefinition(WorkflowDefinition definition)
    {
        Console.WriteLine($"[DynamicFactory] Building workflow: {definition.WorkflowId}");

        // Create a DynamicWorkflow instance with the built Flowchart
        var flowchart = BuildFlowchart(definition);
        return new DynamicWorkflow(definition.WorkflowId, flowchart);
    }

    public async Task<IWorkflow> LoadFromFileAsync(string filePath)
    {
        Console.WriteLine($"[DynamicFactory] Loading workflow from: {filePath}");
        var jsonContent = await File.ReadAllTextAsync(filePath);
        return BuildFromJson(jsonContent);
    }

    #region Flowchart Building

    private Flowchart BuildFlowchart(WorkflowDefinition definition)
    {
        var nodeActivities = new Dictionary<string, IActivity>();
        var activities = new List<IActivity>();

        // 1. Build all node activities
        foreach (var node in definition.Nodes)
        {
            var activity = BuildNode(node);
            nodeActivities[node.Id] = activity;
            activities.Add(activity);
        }

        // 2. Build connections from edges
        var connections = new List<Connection>();
        foreach (var edge in definition.Edges)
        {
            if (!nodeActivities.TryGetValue(edge.From, out var source))
            {
                throw new InvalidOperationException($"Edge references unknown source node: {edge.From}");
            }

            if (!nodeActivities.TryGetValue(edge.To, out var target))
            {
                throw new InvalidOperationException($"Edge references unknown target node: {edge.To}");
            }

            connections.Add(new Connection(source, target));
        }

        Console.WriteLine($"[DynamicFactory] Built {activities.Count} activities, {connections.Count} connections");

        return new Flowchart
        {
            Activities = activities,
            Connections = connections
        };
    }

    private IActivity BuildNode(NodeDefinition node)
    {
        // Handle container types (Sequence)
        if (node.Type.Equals("Sequence", StringComparison.OrdinalIgnoreCase))
        {
            return BuildSequence(node);
        }

        // For simple activities, use the factory
        return _activityBuilder.Create(node.Type, node.Props);
    }

    private Sequence BuildSequence(NodeDefinition node)
    {
        var sequence = new Sequence();

        if (node.Activities != null)
        {
            foreach (var activityDef in node.Activities)
            {
                var activity = _activityBuilder.Create(activityDef.Type, activityDef.Props);
                sequence.Activities.Add(activity);
            }
        }

        return sequence;
    }

    #endregion
}

/// <summary>
/// A dynamically constructed workflow that wraps a Flowchart.
/// </summary>
public class DynamicWorkflow : WorkflowBase
{
    private readonly string _workflowId;
    private readonly Flowchart _flowchart;

    public DynamicWorkflow(string workflowId, Flowchart flowchart)
    {
        _workflowId = workflowId;
        _flowchart = flowchart;
    }

    protected override void Build(IWorkflowBuilder builder)
    {
        builder.Name = _workflowId;
        builder.Root = _flowchart;
    }
}
