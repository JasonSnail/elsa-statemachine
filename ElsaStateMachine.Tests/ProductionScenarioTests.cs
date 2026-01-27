using ElsaStateMachine.Core.Models.Domain;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using ElsaStateMachine.Core.StateMachines.E87_Carrier;
using ElsaStateMachine.Core.StateMachines.E40_ProcessJob;
using ElsaStateMachine.Core.StateMachines.E90_Substrate;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ElsaStateMachine.Tests;

/// <summary>
/// 完整生產情境整合測試
/// 測試 FOUP → Control Job → Process Job → Wafer 的完整流程
/// </summary>
public class ProductionScenarioTests
{
    private readonly CarrierDomainService _carrierService;
    private readonly JobDomainService _jobService;
    private readonly WaferDomainService _waferService;

    public ProductionScenarioTests()
    {
        // 使用 In-Memory Repositories
        var carrierRepo = new InMemoryCarrierRepository();
        var jobRepo = new InMemoryJobRepository();
        var waferRepo = new InMemoryWaferRepository();

        _carrierService = new CarrierDomainService(carrierRepo, NullLogger<CarrierDomainService>.Instance);
        _jobService = new JobDomainService(jobRepo, waferRepo, NullLogger<JobDomainService>.Instance);
        _waferService = new WaferDomainService(waferRepo, NullLogger<WaferDomainService>.Instance);
    }

    /// <summary>
    /// 測試情境 1: 單一 FOUP 完整生產流程
    /// FOUP 到達 -> Bind -> 建立 Job -> 處理 Wafer -> 完成 -> Unload
    /// </summary>
    [Fact]
    public async Task SingleFoup_FullProductionCycle()
    {
        const string carrierId = "FOUP-001";
        const string cjId = "CJ-001";
        const string pjId = "PJ-001";
        const string recipeId = "RECIPE-ETCH-01";
        var waferIds = new[] { "W-001", "W-002", "W-003" };

        // ===== Phase 1: FOUP Arrival & Bind =====
        await _carrierService.BindCarrierAsync(carrierId);
        var carrierState = await _carrierService.GetCurrentStateAsync(carrierId);
        Assert.Equal(E87State.SlotMapVerification, carrierState);

        // Proceed to NotAccessed after SlotMap read
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.SlotMapRead);
        carrierState = await _carrierService.GetCurrentStateAsync(carrierId);
        Assert.Equal(E87State.NotAccessed, carrierState);

        // ===== Phase 1.5: Create Wafers based on SlotMap =====
        // In real scenario, this happens after SlotMap verification
        for (int i = 0; i < waferIds.Length; i++)
        {
            await _waferService.CreateOrGetWaferAsync(waferIds[i], carrierId, i + 1);
        }

        // ===== Phase 2: Create Control Job & Process Job =====
        var cj = await _jobService.CreateControlJobAsync(cjId, carrierId);
        Assert.Equal(E94State.Queued, cj.CurrentState);

        var pj = await _jobService.CreateProcessJobAsync(pjId, cjId, recipeId);
        Assert.Equal(E40State.Creating, pj.CurrentState);
        
        // Assert MaterialList is populated
        Assert.Equal(3, pj.MaterialList.Count);
        Assert.Contains("W-001", pj.MaterialList);
        Assert.Contains("W-003", pj.MaterialList);

        // ===== Phase 3: Start Job Execution =====
        // CJ: Queued -> Selected -> Executing
        await _jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Select);
        await _jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Start);
        var cjState = await _jobService.GetControlJobStateAsync(cjId);
        Assert.Equal(E94State.Executing, cjState);

        // PJ: Creating -> Queued -> SettingUp -> Processing
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.DefineOK);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Queue);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.StartSetup);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.SetupComplete);
        var pjState = await _jobService.GetProcessJobStateAsync(pjId);
        Assert.Equal(E40State.Processing, pjState);

        // ===== Phase 4: Set Carrier to Auto Mode & Proceed =====
        await _carrierService.SetAccessModeAsync(carrierId, E87AccessMode.Auto);
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.ProceedWithCarrier);
        carrierState = await _carrierService.GetCurrentStateAsync(carrierId);
        Assert.Equal(E87State.InAccess, carrierState);

        // ===== Phase 5: Process Wafers (Slot 1-3) =====
        for (int slot = 1; slot <= 3; slot++)
        {
            var waferId = waferIds[slot - 1];
            
            // Wafer already created in Phase 1.5

            
            // Transfer cycle with location tracking:
            // 1. FOUP -> Robot (TransferIn)
            await _waferService.TransferWaferAsync(waferId, "Robot1", E90Trigger.TransferIn);
            // 2. Robot -> PM1 (StartProcess)
            await _waferService.TransferWaferAsync(waferId, "PM1", E90Trigger.StartProcess, "RECIPE-ETCH-01");
            // 3. PM1 -> Robot (CompleteProcess)
            await _waferService.TransferWaferAsync(waferId, "Robot1", E90Trigger.CompleteProcess);
            // 4. Robot -> FOUP (TransferOut)
            await _waferService.TransferWaferAsync(waferId, $"{carrierId}:Slot{slot}", E90Trigger.TransferOut);
            
            var waferState = await _waferService.GetCurrentStateAsync(waferId);
            Assert.Equal(E90State.AtDestination, waferState);
            
            // Verify location tracking
            var location = await _waferService.GetCurrentLocationAsync(waferId);
            Assert.Equal($"{carrierId}:Slot{slot}", location);
        }

        // ===== Phase 6: Complete Jobs =====
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Complete);
        pjState = await _jobService.GetProcessJobStateAsync(pjId);
        Assert.Equal(E40State.ProcessComplete, pjState);

        await _jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Complete);
        cjState = await _jobService.GetControlJobStateAsync(cjId);
        Assert.Equal(E94State.Completed, cjState);

        // ===== Phase 7: Carrier Complete & Unload =====
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.CarrierProcessingComplete);
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.UnloadRequest);
        carrierState = await _carrierService.GetCurrentStateAsync(carrierId);
        Assert.Equal(E87State.ReadyToUnload, carrierState);
    }

    /// <summary>
    /// 測試情境 2: 製程中 Pause/Resume
    /// </summary>
    [Fact]
    public async Task ProcessJob_PauseAndResume()
    {
        const string cjId = "CJ-PAUSE-TEST";
        const string pjId = "PJ-PAUSE-TEST";

        // Setup: Create CJ and PJ, start processing
        await _jobService.CreateControlJobAsync(cjId, "FOUP-PAUSE");
        await _jobService.CreateProcessJobAsync(pjId, cjId, "RECIPE-TEST");

        // Advance PJ to Processing state
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.DefineOK);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Queue);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.StartSetup);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.SetupComplete);

        // Act: Pause
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Pause);
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.PauseCompleted);
        var state = await _jobService.GetProcessJobStateAsync(pjId);
        Assert.Equal(E40State.Paused, state);

        // Act: Resume
        await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Resume);
        state = await _jobService.GetProcessJobStateAsync(pjId);
        Assert.Equal(E40State.Processing, state);
    }

    /// <summary>
    /// 測試情境 3: ControlJob 停止時級聯停止 ProcessJob
    /// </summary>
    [Fact]
    public async Task ControlJob_StopWithCascade()
    {
        const string cjId = "CJ-CASCADE-TEST";
        const string pjId1 = "PJ-CASCADE-1";
        const string pjId2 = "PJ-CASCADE-2";

        // Setup: Create CJ with 2 PJs
        await _jobService.CreateControlJobAsync(cjId, "FOUP-CASCADE");
        await _jobService.CreateProcessJobAsync(pjId1, cjId, "RECIPE-A");
        await _jobService.CreateProcessJobAsync(pjId2, cjId, "RECIPE-B");

        // Advance both PJs to Queued state (where Stop is allowed)
        foreach (var pjId in new[] { pjId1, pjId2 })
        {
            await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.DefineOK);
            await _jobService.UpdateProcessJobStateAsync(pjId, E40Trigger.Queue);
        }

        // Start CJ
        await _jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Select);
        await _jobService.UpdateControlJobStateAsync(cjId, E94Trigger.Start);

        // Act: Stop CJ with cascade
        await _jobService.StopControlJobWithCascadeAsync(cjId);

        // Assert: CJ should be Stopped
        var cjState = await _jobService.GetControlJobStateAsync(cjId);
        Assert.Equal(E94State.Stopped, cjState);

        // Assert: Both PJs should be Stopping
        var pj1State = await _jobService.GetProcessJobStateAsync(pjId1);
        var pj2State = await _jobService.GetProcessJobStateAsync(pjId2);
        Assert.Equal(E40State.Stopping, pj1State);
        Assert.Equal(E40State.Stopping, pj2State);
    }

    /// <summary>
    /// 測試情境 4: Manual Mode 阻擋 Proceed
    /// </summary>
    [Fact]
    public async Task Carrier_ManualModeBlocksProceed()
    {
        const string carrierId = "FOUP-MANUAL";

        // Setup: Bind and advance to NotAccessed
        await _carrierService.BindCarrierAsync(carrierId);
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.SlotMapRead);

        // Default is Manual mode - Proceed should throw
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await _carrierService.UpdateStateAsync(carrierId, E87Trigger.ProceedWithCarrier);
        });

        // Switch to Auto and try again - should succeed
        await _carrierService.SetAccessModeAsync(carrierId, E87AccessMode.Auto);
        await _carrierService.UpdateStateAsync(carrierId, E87Trigger.ProceedWithCarrier);
        
        var state = await _carrierService.GetCurrentStateAsync(carrierId);
        Assert.Equal(E87State.InAccess, state);
    }
}
