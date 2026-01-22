using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using System.Collections.Generic;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for Multi-tier Event Router.
/// </summary>
public class EventRouterTests
{
    #region GetRoute Tests - CEID Range Routing

    [Fact]
    public void GetRoute_CEID_1_Returns_Equipment_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(1);

        Assert.Equal("Equipment", route.TargetLayer);
        Assert.Equal("EquipmentStateMachine", route.WorkflowDefinitionId);
        Assert.Equal("E9", route.SemiStandard);
    }

    [Fact]
    public void GetRoute_CEID_500_Returns_Equipment_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(500);

        Assert.Equal("Equipment", route.TargetLayer);
    }

    [Fact]
    public void GetRoute_CEID_1001_Returns_Material_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(1001);

        Assert.Equal("Material", route.TargetLayer);
        Assert.Equal("FoupWorkflow", route.WorkflowDefinitionId);
        Assert.Equal("E87", route.SemiStandard);
        Assert.Equal("LOAD_REQUEST", route.SignalName);
    }

    [Fact]
    public void GetRoute_CEID_1002_Returns_BIND_Signal()
    {
        var router = CreateRouter();
        var route = router.GetRoute(1002);

        Assert.Equal("BIND", route.SignalName);
    }

    [Fact]
    public void GetRoute_CEID_2001_Returns_Processing_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(2001);

        Assert.Equal("Processing", route.TargetLayer);
        Assert.Equal("LotWorkflow", route.WorkflowDefinitionId);
        Assert.Equal("E40", route.SemiStandard);
        Assert.Equal("JOB_START", route.SignalName);
    }

    [Fact]
    public void GetRoute_CEID_2002_Returns_JOB_COMPLETE_Signal()
    {
        var router = CreateRouter();
        var route = router.GetRoute(2002);

        Assert.Equal("JOB_COMPLETE", route.SignalName);
    }

    [Fact]
    public void GetRoute_CEID_3001_Returns_Wafer_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(3001);

        Assert.Equal("Wafer", route.TargetLayer);
        Assert.Equal("WaferWorkflow", route.WorkflowDefinitionId);
        Assert.Equal("WAFER_START", route.SignalName);
    }

    [Fact]
    public void GetRoute_CEID_4000_Returns_Unknown_Layer()
    {
        var router = CreateRouter();
        var route = router.GetRoute(4000);

        Assert.Equal("Unknown", route.TargetLayer);
    }

    #endregion

    #region Custom Route Tests

    [Fact]
    public void RegisterRoute_OverridesDefaultRoute()
    {
        var router = CreateRouter();

        // Register custom route for CEID 1001
        router.RegisterRoute(1001, new EventRouteInfo
        {
            TargetLayer = "CustomLayer",
            WorkflowDefinitionId = "CustomWorkflow",
            SignalName = "CUSTOM_SIGNAL"
        });

        var route = router.GetRoute(1001);

        Assert.Equal("CustomLayer", route.TargetLayer);
        Assert.Equal("CustomWorkflow", route.WorkflowDefinitionId);
        Assert.Equal("CUSTOM_SIGNAL", route.SignalName);
    }

    #endregion

    #region CorrelationId Parameter Tests

    [Fact]
    public void GetRoute_MaterialLayer_HasCarrierIDParameter()
    {
        var router = CreateRouter();
        var route = router.GetRoute(1001);

        Assert.Equal("CarrierID", route.CorrelationIdParameter);
    }

    [Fact]
    public void GetRoute_ProcessingLayer_HasLotIDParameter()
    {
        var router = CreateRouter();
        var route = router.GetRoute(2001);

        Assert.Equal("LotID", route.CorrelationIdParameter);
    }

    [Fact]
    public void GetRoute_WaferLayer_HasWaferIDParameter()
    {
        var router = CreateRouter();
        var route = router.GetRoute(3001);

        Assert.Equal("WaferID", route.CorrelationIdParameter);
    }

    #endregion

    #region Signal Name Mapping Tests

    [Theory]
    [InlineData(1, "EQUIPMENT_OFFLINE")]
    [InlineData(2, "INIT_COMPLETE")]
    [InlineData(3, "ONLINE_SUCCESS")]
    [InlineData(5, "ALARM_SET")]
    [InlineData(6, "ALARM_CLEAR")]
    public void GetRoute_EquipmentCEID_ReturnsCorrectSignalName(int ceid, string expectedSignal)
    {
        var router = CreateRouter();
        var route = router.GetRoute(ceid);

        Assert.Equal(expectedSignal, route.SignalName);
    }

    [Theory]
    [InlineData(1001, "LOAD_REQUEST")]
    [InlineData(1002, "BIND")]
    [InlineData(1003, "UNLOAD_REQUEST")]
    [InlineData(1004, "UNBIND")]
    public void GetRoute_MaterialCEID_ReturnsCorrectSignalName(int ceid, string expectedSignal)
    {
        var router = CreateRouter();
        var route = router.GetRoute(ceid);

        Assert.Equal(expectedSignal, route.SignalName);
    }

    [Theory]
    [InlineData(2001, "JOB_START")]
    [InlineData(2002, "JOB_COMPLETE")]
    [InlineData(2005, "JOB_ABORT")]
    public void GetRoute_ProcessingCEID_ReturnsCorrectSignalName(int ceid, string expectedSignal)
    {
        var router = CreateRouter();
        var route = router.GetRoute(ceid);

        Assert.Equal(expectedSignal, route.SignalName);
    }

    #endregion

    #region Helper Methods

    private static EventRouter CreateRouter()
    {
        // Create a mock signal publisher for testing
        return new EventRouter(new MockSignalPublisher());
    }

    private class MockSignalPublisher : ISignalPublisher
    {
        public Task PublishAsync(string signalName, object? data = null) => Task.CompletedTask;
        public Task PublishAsync(string signalName, string correlationId, object? data = null) => Task.CompletedTask;
        public Task PublishBroadcastAsync(string signalName, object? data = null) => Task.CompletedTask;
        public Task PublishSignalAsync(string signalName, Dictionary<string, object> payload, string? correlationId = null, System.Threading.CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    #endregion
}
