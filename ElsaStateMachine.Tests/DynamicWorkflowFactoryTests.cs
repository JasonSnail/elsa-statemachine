using Xunit;
using ElsaStateMachine.Core.Models.Schema;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Workflows.Services;
using Elsa.Workflows.Activities;
using System.Text.Json;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for Dynamic Workflow Factory components.
/// </summary>
public class DynamicWorkflowFactoryTests
{
    private readonly ActivityRegistry _activityRegistry;
    private readonly DynamicWorkflowFactory _factory;

    public DynamicWorkflowFactoryTests()
    {
        _activityRegistry = new ActivityRegistry();
        _factory = new DynamicWorkflowFactory(_activityRegistry);
    }

    #region ActivityRegistry Tests

    [Fact]
    public void ActivityRegistry_CanCreate_WriteLine()
    {
        Assert.True(_activityRegistry.CanCreate("WriteLine"));
    }

    [Fact]
    public void ActivityRegistry_CanCreate_UpdateSemiState()
    {
        Assert.True(_activityRegistry.CanCreate("UpdateSemiState"));
    }

    [Fact]
    public void ActivityRegistry_CanCreate_WaitGemEvent()
    {
        Assert.True(_activityRegistry.CanCreate("WaitGemEvent"));
    }

    [Fact]
    public void ActivityRegistry_CanCreate_IsCaseInsensitive()
    {
        Assert.True(_activityRegistry.CanCreate("writeline"));
        Assert.True(_activityRegistry.CanCreate("WRITELINE"));
        Assert.True(_activityRegistry.CanCreate("WriteLine"));
    }

    [Fact]
    public void ActivityRegistry_Create_WriteLine_ReturnsCorrectType()
    {
        var props = new Dictionary<string, object> { ["Text"] = "Hello World" };
        var activity = _activityRegistry.Create("WriteLine", props);

        Assert.IsType<WriteLine>(activity);
    }

    [Fact]
    public void ActivityRegistry_Create_UnknownType_ThrowsNotSupportedException()
    {
        Assert.Throws<NotSupportedException>(() =>
            _activityRegistry.Create("UnknownActivityType", null)
        );
    }

    [Fact]
    public void ActivityRegistry_GetRegisteredTypes_ReturnsAllTypes()
    {
        var types = _activityRegistry.GetRegisteredTypes().ToList();

        Assert.Contains("WriteLine", types);
        Assert.Contains("UpdateSemiState", types);
        Assert.Contains("WaitGemEvent", types);
        Assert.Contains("DispatchWorkflow", types);
        Assert.Contains("Sequence", types);
    }

    #endregion

    #region WorkflowDefinition Parsing Tests

    [Fact]
    public void ParseDefinition_ValidJson_ReturnsWorkflowDefinition()
    {
        var json = """
        {
            "WorkflowId": "TestWorkflow",
            "Type": "PerInstance",
            "CorrelationKey": "CarrierID",
            "Nodes": [
                { "Id": "Node1", "Type": "WriteLine", "Props": { "Text": "Hello" } }
            ],
            "Edges": []
        }
        """;

        var definition = _factory.ParseDefinition(json);

        Assert.Equal("TestWorkflow", definition.WorkflowId);
        Assert.Equal("PerInstance", definition.Type);
        Assert.Equal("CarrierID", definition.CorrelationKey);
        Assert.Single(definition.Nodes);
        Assert.Empty(definition.Edges);
    }

    [Fact]
    public void ParseDefinition_WithNodes_ParsesCorrectly()
    {
        var json = """
        {
            "WorkflowId": "TestWorkflow",
            "Nodes": [
                { "Id": "Node1", "Type": "WriteLine", "Props": { "Text": "Hello" } },
                { "Id": "Node2", "Type": "WaitGemEvent", "Props": { "Signal": "TEST_SIGNAL" } }
            ],
            "Edges": [
                { "From": "Node1", "To": "Node2" }
            ]
        }
        """;

        var definition = _factory.ParseDefinition(json);

        Assert.Equal(2, definition.Nodes.Count);
        Assert.Single(definition.Edges);
        Assert.Equal("Node1", definition.Edges[0].From);
        Assert.Equal("Node2", definition.Edges[0].To);
    }

    [Fact]
    public void ParseDefinition_E9StateMachine_ParsesStatesAndTransitions()
    {
        var json = """
        {
            "WorkflowId": "EquipmentStateMachine",
            "Type": "Singleton",
            "SEMI_Standard": "E9",
            "States": [
                { "Name": "IDLE", "AllowedTransitions": ["EXECUTING", "ALARM"] },
                { "Name": "EXECUTING", "AllowedTransitions": ["IDLE", "ALARM"] }
            ],
            "Transitions": [
                { "From": "IDLE", "To": "EXECUTING", "Trigger": { "Type": "Signal", "Name": "JOB_START" } }
            ],
            "Nodes": [],
            "Edges": []
        }
        """;

        var definition = _factory.ParseDefinition(json);

        Assert.Equal("EquipmentStateMachine", definition.WorkflowId);
        Assert.Equal("Singleton", definition.Type);
        Assert.Equal("E9", definition.SemiStandard);
        Assert.NotNull(definition.States);
        Assert.Equal(2, definition.States.Count);
        Assert.NotNull(definition.Transitions);
        Assert.Single(definition.Transitions);
        Assert.Equal("JOB_START", definition.Transitions[0].Trigger?.Name);
    }

    #endregion

    #region BuildFromJson Tests

    [Fact]
    public void BuildFromJson_SimpleWorkflow_CreatesValidWorkflow()
    {
        var json = """
        {
            "WorkflowId": "SimpleWorkflow",
            "Nodes": [
                { "Id": "Step1", "Type": "WriteLine", "Props": { "Text": "Step 1" } },
                { "Id": "Step2", "Type": "WriteLine", "Props": { "Text": "Step 2" } }
            ],
            "Edges": [
                { "From": "Step1", "To": "Step2" }
            ]
        }
        """;

        var workflow = _factory.BuildFromJson(json);

        Assert.NotNull(workflow);
    }

    [Fact]
    public void BuildFromJson_SequenceWithActivities_CreatesValidWorkflow()
    {
        var json = """
        {
            "WorkflowId": "SequenceWorkflow",
            "Nodes": [
                {
                    "Id": "MainSequence",
                    "Type": "Sequence",
                    "Activities": [
                        { "Type": "WriteLine", "Props": { "Text": "Line 1" } },
                        { "Type": "WriteLine", "Props": { "Text": "Line 2" } }
                    ]
                }
            ],
            "Edges": []
        }
        """;

        var workflow = _factory.BuildFromJson(json);

        Assert.NotNull(workflow);
    }

    #endregion
}
