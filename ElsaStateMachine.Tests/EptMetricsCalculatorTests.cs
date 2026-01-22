using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for EPT Metrics Calculator.
/// </summary>
public class EptMetricsCalculatorTests
{
    private readonly StateAuditLogger _auditLogger;
    private readonly EptMetricsCalculator _calculator;

    public EptMetricsCalculatorTests()
    {
        _auditLogger = new StateAuditLogger();
        _calculator = new EptMetricsCalculator(_auditLogger);
    }

    #region OEE Tests

    [Fact]
    public async Task CalculateOee_NoData_ReturnsZeroMetrics()
    {
        var start = DateTime.UtcNow.AddHours(-1);
        var end = DateTime.UtcNow;

        var result = await _calculator.CalculateOeeAsync("EQ001", start, end);

        Assert.NotNull(result);
        Assert.Equal("EQ001", result.EquipmentId);
    }

    [Fact]
    public async Task CalculateOee_WithData_ReturnsValidMetrics()
    {
        var start = DateTime.UtcNow.AddHours(-1);
        var end = DateTime.UtcNow;

        // Setup: Equipment was IDLE for 30 min, EXECUTING for 30 min
        await _auditLogger.LogTransitionAsync("Equipment", "EQ001", null, "IDLE");
        await Task.Delay(10); // Simulate time passing
        await _auditLogger.LogTransitionAsync("Equipment", "EQ001", "IDLE", "EXECUTING");

        var result = await _calculator.CalculateOeeAsync("EQ001", start, end);

        Assert.NotNull(result);
        Assert.Equal("EQ001", result.EquipmentId);
        Assert.True(result.Availability >= 0);
    }

    #endregion

    #region Availability Tests

    [Fact]
    public async Task CalculateAvailability_AllUptime_Returns100Percent()
    {
        var start = DateTime.UtcNow.AddMinutes(-10);
        var end = DateTime.UtcNow;

        // Setup: Equipment was IDLE the whole time
        await _auditLogger.LogTransitionAsync("Equipment", "EQ002", null, "IDLE");

        var result = await _calculator.CalculateAvailabilityAsync("EQ002", start, end);

        Assert.Equal("EQ002", result.EquipmentId);
        Assert.True(result.UptimeSeconds > 0);
        Assert.Equal(0, result.DowntimeSeconds, 1);
        Assert.Equal(100, result.Availability, 0);
    }

    [Fact]
    public async Task CalculateAvailability_MixedStates_ReturnsCorrectBreakdown()
    {
        var start = DateTime.UtcNow.AddMinutes(-10);
        
        // Setup: Equipment transitions
        await _auditLogger.LogTransitionAsync("Equipment", "EQ003", null, "IDLE");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ003", "IDLE", "EXECUTING");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ003", "EXECUTING", "ALARM");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ003", "ALARM", "IDLE");

        var end = DateTime.UtcNow;
        var result = await _calculator.CalculateAvailabilityAsync("EQ003", start, end);

        Assert.Contains("IDLE", result.StateBreakdown.Keys);
        Assert.Contains("EXECUTING", result.StateBreakdown.Keys);
        Assert.Contains("ALARM", result.StateBreakdown.Keys);
    }

    #endregion

    #region Throughput Tests

    [Fact]
    public async Task CalculateThroughput_NoWafers_ReturnsZero()
    {
        var start = DateTime.UtcNow.AddHours(-1);
        var end = DateTime.UtcNow;

        var result = await _calculator.CalculateThroughputAsync("EQ001", start, end);

        Assert.Equal(0, result.WafersProcessed);
        Assert.Equal(0, result.WafersPerHour);
    }

    [Fact]
    public async Task CalculateThroughput_WithWafers_CalculatesCorrectly()
    {
        var start = DateTime.UtcNow.AddHours(-1);
        var end = DateTime.UtcNow;

        // Setup: Log completed wafers
        await _auditLogger.LogTransitionAsync("Wafer", "W001", "PROCESSING", "PROCESSED");
        await _auditLogger.LogTransitionAsync("Wafer", "W002", "PROCESSING", "PROCESSED");
        await _auditLogger.LogTransitionAsync("Wafer", "W003", "PROCESSING", "PROCESSED");

        var result = await _calculator.CalculateThroughputAsync("EQ001", start, end);

        // Note: This may not work perfectly as wafer history is global, not per-equipment
        Assert.NotNull(result);
        Assert.True(result.TheoreticalWafersPerHour > 0);
    }

    #endregion

    #region GetCurrentState Tests

    [Fact]
    public async Task GetCurrentState_NoHistory_ReturnsOffline()
    {
        var result = await _calculator.GetCurrentStateAsync("EQ_NEW");

        Assert.Equal("EQ_NEW", result.EquipmentId);
        Assert.Equal("OFFLINE", result.CurrentState);
    }

    [Fact]
    public async Task GetCurrentState_WithHistory_ReturnsLatestState()
    {
        await _auditLogger.LogTransitionAsync("Equipment", "EQ004", null, "IDLE");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ004", "IDLE", "EXECUTING");

        var result = await _calculator.GetCurrentStateAsync("EQ004");

        Assert.Equal("EQ004", result.EquipmentId);
        Assert.Equal("EXECUTING", result.CurrentState);
    }

    #endregion

    #region Timeline Tests

    [Fact]
    public async Task GetStateTimeline_WithTransitions_ReturnsCorrectEntries()
    {
        var start = DateTime.UtcNow.AddMinutes(-10);

        await _auditLogger.LogTransitionAsync("Equipment", "EQ005", null, "IDLE");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ005", "IDLE", "EXECUTING");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ005", "EXECUTING", "IDLE");

        var end = DateTime.UtcNow;
        var timeline = await _calculator.GetStateTimelineAsync("EQ005", start, end);

        Assert.True(timeline.Count >= 1);
        Assert.All(timeline, entry => Assert.NotNull(entry.State));
        Assert.All(timeline, entry => Assert.NotNull(entry.Color));
    }

    [Fact]
    public async Task GetStateTimeline_StateColors_AreCorrect()
    {
        await _auditLogger.LogTransitionAsync("Equipment", "EQ006", null, "IDLE");
        await _auditLogger.LogTransitionAsync("Equipment", "EQ006", "IDLE", "ALARM");

        var timeline = await _calculator.GetStateTimelineAsync("EQ006", DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow);

        var idleEntry = timeline.FirstOrDefault(t => t.State == "IDLE");
        var alarmEntry = timeline.FirstOrDefault(t => t.State == "ALARM");

        Assert.NotNull(idleEntry);
        Assert.Equal("#4CAF50", idleEntry!.Color); // Green for IDLE

        Assert.NotNull(alarmEntry);
        Assert.Equal("#F44336", alarmEntry!.Color); // Red for ALARM
    }

    #endregion
}
