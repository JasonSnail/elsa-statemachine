using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using ElsaStateMachine.Core.StateMachines.E90_Substrate;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Tests for Wafer location tracking functionality (SEMI E90)
/// </summary>
public class WaferLocationTrackingTests
{
    private readonly WaferDomainService _waferService;

    public WaferLocationTrackingTests()
    {
        var waferRepo = new InMemoryWaferRepository();
        _waferService = new WaferDomainService(waferRepo, NullLogger<WaferDomainService>.Instance);
    }

    [Fact]
    public async Task CreateWafer_Should_SetInitialLocation()
    {
        // Act
        var wafer = await _waferService.CreateOrGetWaferAsync("W-001", "FOUP-001", 1);

        // Assert
        Assert.Equal("FOUP-001:Slot1", wafer.CurrentLocation);
        Assert.Single(wafer.LocationHistory);
        Assert.Equal("FOUP-001:Slot1", wafer.LocationHistory[0].ToLocation);
    }

    [Fact]
    public async Task TransferWafer_Should_UpdateLocation_And_RecordHistory()
    {
        // Arrange
        await _waferService.CreateOrGetWaferAsync("W-002", "FOUP-001", 2);

        // Act: Transfer to Robot
        await _waferService.TransferWaferAsync("W-002", "Robot1", E90Trigger.TransferIn);

        // Assert
        var location = await _waferService.GetCurrentLocationAsync("W-002");
        Assert.Equal("Robot1", location);

        var history = (await _waferService.GetLocationHistoryAsync("W-002")).ToList();
        Assert.Equal(2, history.Count);
        Assert.Equal("FOUP-001:Slot2", history[1].FromLocation);
        Assert.Equal("Robot1", history[1].ToLocation);
    }

    [Fact]
    public async Task TransferWafer_FullProcessingCycle_Should_TrackAllLocations()
    {
        // Arrange
        await _waferService.CreateOrGetWaferAsync("W-003", "FOUP-001", 3);

        // Act: Full processing cycle
        // 1. FOUP -> Robot
        await _waferService.TransferWaferAsync("W-003", "Robot1", E90Trigger.TransferIn);
        
        // 2. Robot -> PM1 (Process Module)
        await _waferService.TransferWaferAsync("W-003", "PM1", E90Trigger.StartProcess, recipe: "RECIPE-ETCH");
        
        // 3. PM1 -> Robot (after processing)
        await _waferService.TransferWaferAsync("W-003", "Robot1", E90Trigger.CompleteProcess);
        
        // 4. Robot -> FOUP (back to carrier)
        await _waferService.TransferWaferAsync("W-003", "FOUP-001:Slot3", E90Trigger.TransferOut);

        // Assert
        var finalLocation = await _waferService.GetCurrentLocationAsync("W-003");
        Assert.Equal("FOUP-001:Slot3", finalLocation);

        var state = await _waferService.GetCurrentStateAsync("W-003");
        Assert.Equal(E90State.AtDestination, state);

        var history = (await _waferService.GetLocationHistoryAsync("W-003")).ToList();
        Assert.Equal(5, history.Count); // Initial + 4 transfers
        
        // Verify recipe was recorded
        var pmRecord = history.FirstOrDefault(h => h.ToLocation == "PM1");
        Assert.NotNull(pmRecord);
        Assert.Equal("RECIPE-ETCH", pmRecord!.ProcessRecipe);
    }

    [Fact]
    public async Task TransferWafer_Should_TrackPreviousLocation()
    {
        // Arrange
        var wafer = await _waferService.CreateOrGetWaferAsync("W-004", "FOUP-002", 1);
        
        // Act
        await _waferService.TransferWaferAsync("W-004", "Robot1", E90Trigger.TransferIn);

        // Assert - need to get fresh wafer from repo to check PreviousLocation
        // Since we don't have direct access, we check history
        var history = (await _waferService.GetLocationHistoryAsync("W-004")).ToList();
        var lastRecord = history.Last();
        Assert.Equal("FOUP-002:Slot1", lastRecord.FromLocation);
        Assert.Equal("Robot1", lastRecord.ToLocation);
    }
}
