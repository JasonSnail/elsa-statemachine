using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;
using ElsaStateMachine.Workflows.Services;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for JSON Schema Validator.
/// </summary>
public class WorkflowSchemaValidatorTests
{
    private readonly WorkflowSchemaValidator _validator;

    public WorkflowSchemaValidatorTests()
    {
        _validator = new WorkflowSchemaValidator(new ActivityRegistry());
    }

    #region Required Fields Tests

    [Fact]
    public void Validate_MissingWorkflowId_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "MISSING_WORKFLOW_ID");
    }

    [Fact]
    public void Validate_EmptyNodesAndStates_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>()
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "MISSING_NODES");
    }

    [Fact]
    public void Validate_ValidWorkflow_ReturnsSuccess()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.True(result.IsValid);
    }

    #endregion

    #region Node ID Uniqueness Tests

    [Fact]
    public void Validate_DuplicateNodeIds_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" },
                new NodeDefinition { Id = "Node1", Type = "WriteLine" } // Duplicate
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "DUPLICATE_NODE_ID");
    }

    #endregion

    #region Edge Reference Tests

    [Fact]
    public void Validate_EdgeReferencesUnknownSource_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" },
                new NodeDefinition { Id = "Node2", Type = "WriteLine" }
            },
            Edges = new List<EdgeDefinition>
            {
                new EdgeDefinition { From = "UnknownNode", To = "Node2" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "INVALID_EDGE_SOURCE");
    }

    [Fact]
    public void Validate_EdgeReferencesUnknownTarget_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" }
            },
            Edges = new List<EdgeDefinition>
            {
                new EdgeDefinition { From = "Node1", To = "UnknownNode" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "INVALID_EDGE_TARGET");
    }

    [Fact]
    public void Validate_SelfReferencingEdge_ReturnsWarning()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "WriteLine" }
            },
            Edges = new List<EdgeDefinition>
            {
                new EdgeDefinition { From = "Node1", To = "Node1" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.True(result.IsValid); // Self-referencing is a warning, not an error
        Assert.Contains(result.Warnings, w => w.Code == "SELF_REFERENCING_EDGE");
    }

    #endregion

    #region Activity Type Tests

    [Fact]
    public void Validate_UnsupportedActivityType_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Node1", Type = "UnsupportedType" }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "UNSUPPORTED_ACTIVITY_TYPE");
    }

    [Fact]
    public void Validate_SequenceNodeWithUnsupportedActivity_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition 
                { 
                    Id = "Node1", 
                    Type = "Sequence",
                    Activities = new List<ActivityDefinition>
                    {
                        new ActivityDefinition { Type = "UnsupportedNestedType" }
                    }
                }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "UNSUPPORTED_ACTIVITY_TYPE");
    }

    #endregion

    #region Unreachable Node Tests

    [Fact]
    public void Validate_UnreachableNode_ReturnsWarning()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestWorkflow",
            Nodes = new List<NodeDefinition>
            {
                new NodeDefinition { Id = "Start", Type = "WriteLine" },
                new NodeDefinition { Id = "Connected", Type = "WriteLine" },
                new NodeDefinition { Id = "Unreachable", Type = "WriteLine" }
            },
            Edges = new List<EdgeDefinition>
            {
                new EdgeDefinition { From = "Start", To = "Connected" }
                // No edge to "Unreachable"
            }
        };

        var result = _validator.Validate(definition);

        Assert.True(result.IsValid); // Unreachable is a warning, not an error
        Assert.Contains(result.Warnings, w => w.Code == "UNREACHABLE_NODE");
    }

    #endregion

    #region State Transition Tests

    [Fact]
    public void Validate_StateWithInvalidTransitionTarget_ReturnsError()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestStateMachine",
            States = new List<StateDefinition>
            {
                new StateDefinition 
                { 
                    Name = "Start", 
                    AllowedTransitions = new List<string> { "UnknownState" } 
                }
            }
        };

        var result = _validator.Validate(definition);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == "INVALID_STATE_TRANSITION");
    }

    [Fact]
    public void Validate_ValidStateMachine_ReturnsSuccess()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "TestStateMachine",
            States = new List<StateDefinition>
            {
                new StateDefinition { Name = "IDLE", AllowedTransitions = new List<string> { "EXECUTING" } },
                new StateDefinition { Name = "EXECUTING", AllowedTransitions = new List<string> { "IDLE" } }
            }
        };

        var result = _validator.Validate(definition);

        Assert.True(result.IsValid);
    }

    #endregion

    #region ValidateOrThrow Tests

    [Fact]
    public void ValidateOrThrow_InvalidWorkflow_ThrowsException()
    {
        var definition = new WorkflowDefinition
        {
            WorkflowId = "",
            Nodes = new List<NodeDefinition>()
        };

        Assert.Throws<WorkflowSchemaValidationException>(() =>
            _validator.ValidateOrThrow(definition)
        );
    }

    #endregion
}
