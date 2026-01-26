using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for WorkflowDslConverter.
/// </summary>
public class WorkflowDslConverterTests
{
    private readonly WorkflowDslConverter _converter;

    public WorkflowDslConverterTests()
    {
        _converter = new WorkflowDslConverter();
    }

    #region Basic Conversion Tests

    [Fact]
    public void ConvertToElsaDsl_SimpleWorkflow_ProducesValidJson()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Type = "PerInstance",
            Nodes = new List<NodeDefinition>
            {
                new() { Id = "Start", Type = "WriteLine", Props = new() { ["Text"] = "Hello" } }
            }
        };

        var dsl = _converter.ConvertToElsaDsl(definition);

        Assert.Contains("\"definitionId\": \"TestWorkflow\"", dsl);
        Assert.Contains("\"type\": \"Elsa.Flowchart\"", dsl);
        Assert.Contains("\"type\": \"Elsa.WriteLine\"", dsl);
    }

    [Fact]
    public void ConvertToElsaDsl_WithEdges_ProducesConnections()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new() { Id = "Node1", Type = "WriteLine" },
                new() { Id = "Node2", Type = "WriteLine" }
            },
            Edges = new List<EdgeDefinition>
            {
                new() { From = "Node1", To = "Node2" }
            }
        };

        var dsl = _converter.ConvertToElsaDsl(definition);

        Assert.Contains("\"connections\"", dsl);
        Assert.Contains("\"source\"", dsl);
        Assert.Contains("\"target\"", dsl);
    }

    #endregion

    #region StateMachine Conversion Tests

    [Fact]
    public void ConvertToElsaDsl_StateMachine_ConvertsStatesToSequences()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestStateMachine",
            SemiStandard = "E9",
            States = new List<StateDefinition>
            {
                new() 
                { 
                    Name = "IDLE", 
                    AllowedTransitions = new List<string> { "EXECUTING" },
                    OnEntry = new List<ActivityDefinition>
                    {
                        new() { Type = "WriteLine", Props = new() { ["Text"] = "Entering IDLE" } }
                    }
                },
                new() { Name = "EXECUTING", AllowedTransitions = new List<string> { "IDLE" } }
            }
        };

        var dsl = _converter.ConvertToElsaDsl(definition);

        Assert.Contains("\"id\": \"IDLE\"", dsl);
        Assert.Contains("\"id\": \"EXECUTING\"", dsl);
        Assert.Contains("Elsa.Sequence", dsl);
    }

    [Fact]
    public void ConvertToElsaDsl_StateMachine_IncludesTransitions()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestStateMachine",
            States = new List<StateDefinition>
            {
                new() { Name = "IDLE" },
                new() { Name = "EXECUTING" }
            },
            Transitions = new List<TransitionDefinition>
            {
                new() 
                { 
                    From = "IDLE", 
                    To = "EXECUTING", 
                    Trigger = new TriggerDefinition { Type = "Signal", Name = "START" } 
                }
            }
        };

        var dsl = _converter.ConvertToElsaDsl(definition);

        Assert.Contains("\"connections\"", dsl);
    }

    #endregion

    #region Type Mapping Tests

    [Fact]
    public void GetElsaActivityType_CustomType_ReturnsCorrectMapping()
    {
        Assert.Equal("Elsa.Sequence", _converter.GetElsaActivityType("Sequence"));
        Assert.Equal("Elsa.WriteLine", _converter.GetElsaActivityType("WriteLine"));
        Assert.Equal("ElsaStateMachine.UpdateSemiState", _converter.GetElsaActivityType("UpdateSemiState"));
    }

    [Fact]
    public void GetElsaActivityType_UnknownType_ReturnsElsaPrefix()
    {
        var result = _converter.GetElsaActivityType("UnknownActivity");
        Assert.Equal("Elsa.UnknownActivity", result);
    }

    #endregion

    #region Metadata Tests

    [Fact]
    public void ConvertToElsaDsl_WithSemiStandard_IncludesCustomProperties()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "E9Workflow",
            SemiStandard = "E9",
            CorrelationKey = "EquipmentId",
            Nodes = new List<NodeDefinition>
            {
                new() { Id = "Start", Type = "WriteLine" }
            }
        };

        var dsl = _converter.ConvertToElsaDsl(definition);

        Assert.Contains("\"semiStandard\": \"E9\"", dsl);
        Assert.Contains("\"correlationKey\": \"EquipmentId\"", dsl);
    }

    #endregion

    #region Round-Trip Tests

    [Fact]
    public void ConvertToElsaWorkflowObject_ReturnsJsonObject()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new() { Id = "Start", Type = "WriteLine" }
            }
        };

        var result = _converter.ConvertToElsaWorkflowObject(definition);

        Assert.NotNull(result);
    }

    #endregion
}
