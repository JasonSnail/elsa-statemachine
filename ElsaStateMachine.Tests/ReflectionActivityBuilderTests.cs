using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;
using ElsaStateMachine.Workflows.Activities;
using Microsoft.Extensions.DependencyInjection;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for ReflectionActivityBuilder.
/// </summary>
public class ReflectionActivityBuilderTests
{
    private readonly ReflectionActivityBuilder _builder;

    public ReflectionActivityBuilderTests()
    {
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();
        
        // Scan the Workflows assembly for [ActivityDefinition] marked classes
        _builder = new ReflectionActivityBuilder(
            serviceProvider,
            typeof(UpdateSemiState).Assembly);
    }

    #region Auto-Discovery Tests

    [Fact]
    public void ReflectionBuilder_AutoDiscovers_UpdateSemiState()
    {
        Assert.True(_builder.CanCreate("UpdateSemiState"));
    }

    [Fact]
    public void ReflectionBuilder_AutoDiscovers_WaitGemEvent()
    {
        Assert.True(_builder.CanCreate("WaitGemEvent"));
    }

    [Fact]
    public void ReflectionBuilder_Registers_BuiltInActivities()
    {
        // Built-in Elsa activities should be registered
        Assert.True(_builder.CanCreate("WriteLine"));
        Assert.True(_builder.CanCreate("Sequence"));
        Assert.True(_builder.CanCreate("Inline"));
    }

    [Fact]
    public void ReflectionBuilder_GetRegisteredTypes_ReturnsAllTypes()
    {
        var types = _builder.GetRegisteredTypes().ToList();
        
        Assert.Contains("UpdateSemiState", types);
        Assert.Contains("WaitGemEvent", types);
        Assert.Contains("WriteLine", types);
        Assert.Contains("Sequence", types);
    }

    #endregion

    #region Activity Creation Tests

    [Fact]
    public void ReflectionBuilder_Create_WriteLine_WithText()
    {
        var activity = _builder.Create("WriteLine", new Dictionary<string, object>
        {
            ["Text"] = "Hello World"
        });

        Assert.NotNull(activity);
        Assert.IsType<Elsa.Workflows.Activities.WriteLine>(activity);
    }

    [Fact]
    public void ReflectionBuilder_Create_UpdateSemiState_WithProps()
    {
        var activity = _builder.Create("UpdateSemiState", new Dictionary<string, object>
        {
            ["EntityType"] = "Equipment",
            ["EntityId"] = "EQ-001",
            ["State"] = "IDLE"
        });

        Assert.NotNull(activity);
        Assert.IsType<UpdateSemiState>(activity);
    }

    [Fact]
    public void ReflectionBuilder_Create_WaitGemEvent_WithProps()
    {
        var activity = _builder.Create("WaitGemEvent", new Dictionary<string, object>
        {
            ["SignalName"] = "JOB_START",
            ["CorrelationId"] = "FOUP-001"
        });

        Assert.NotNull(activity);
        Assert.IsType<WaitGemEvent>(activity);
    }

    [Fact]
    public void ReflectionBuilder_Create_UnsupportedType_ThrowsException()
    {
        Assert.Throws<NotSupportedException>(() =>
            _builder.Create("UnsupportedActivityType", null));
    }

    #endregion

    #region Case Insensitivity Tests

    [Fact]
    public void ReflectionBuilder_CanCreate_IsCaseInsensitive()
    {
        Assert.True(_builder.CanCreate("updatesemistate"));
        Assert.True(_builder.CanCreate("UPDATESEMISTATE"));
        Assert.True(_builder.CanCreate("UpdateSemiState"));
    }

    [Fact]
    public void ReflectionBuilder_Create_IsCaseInsensitive()
    {
        var activity1 = _builder.Create("writeline", new Dictionary<string, object> { ["Text"] = "Test" });
        var activity2 = _builder.Create("WRITELINE", new Dictionary<string, object> { ["Text"] = "Test" });
        
        Assert.NotNull(activity1);
        Assert.NotNull(activity2);
    }

    #endregion
}
