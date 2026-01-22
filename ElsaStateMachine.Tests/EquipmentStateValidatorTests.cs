using Xunit;
using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Tests;

/// <summary>
/// Unit tests for SEMI E9 Equipment State Validator.
/// </summary>
public class EquipmentStateValidatorTests
{
    private readonly EquipmentStateValidator _validator;

    public EquipmentStateValidatorTests()
    {
        _validator = new EquipmentStateValidator();
    }

    #region Equipment State Transition Tests (SEMI E9)

    [Fact]
    public void Equipment_OFFLINE_To_ATTEMPT_ONLINE_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "OFFLINE", "ATTEMPT_ONLINE"));
    }

    [Fact]
    public void Equipment_ATTEMPT_ONLINE_To_IDLE_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "ATTEMPT_ONLINE", "IDLE"));
    }

    [Fact]
    public void Equipment_IDLE_To_EXECUTING_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "IDLE", "EXECUTING"));
    }

    [Fact]
    public void Equipment_EXECUTING_To_IDLE_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "EXECUTING", "IDLE"));
    }

    [Fact]
    public void Equipment_Any_To_ALARM_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "IDLE", "ALARM"));
        Assert.True(_validator.IsTransitionAllowed("Equipment", "EXECUTING", "ALARM"));
    }

    [Fact]
    public void Equipment_ALARM_To_IDLE_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "ALARM", "IDLE"));
    }

    [Fact]
    public void Equipment_OFFLINE_To_EXECUTING_IsNotAllowed()
    {
        Assert.False(_validator.IsTransitionAllowed("Equipment", "OFFLINE", "EXECUTING"));
    }

    [Fact]
    public void Equipment_EXECUTING_To_OFFLINE_IsNotAllowed()
    {
        Assert.False(_validator.IsTransitionAllowed("Equipment", "EXECUTING", "OFFLINE"));
    }

    [Fact]
    public void Equipment_ThrowIfInvalid_ThrowsOnIllegalTransition()
    {
        Assert.Throws<InvalidStateTransitionException>(() =>
            _validator.ThrowIfInvalid("Equipment", "OFFLINE", "EXECUTING")
        );
    }

    #endregion

    #region Carrier State Transition Tests (SEMI E87)

    [Fact]
    public void Carrier_OUT_OF_SERVICE_To_IN_SERVICE_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Carrier", "OUT_OF_SERVICE", "IN_SERVICE"));
    }

    [Fact]
    public void Carrier_IN_SERVICE_To_TRANSFER_READY_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Carrier", "IN_SERVICE", "TRANSFER_READY"));
    }

    [Fact]
    public void Carrier_ReadyToLoad_To_InService_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Carrier", "ReadyToLoad", "InService"));
    }

    #endregion

    #region Lot/Job State Transition Tests (SEMI E40)

    [Fact]
    public void Lot_QUEUED_To_PROCESSING_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Lot", "QUEUED", "PROCESSING"));
    }

    [Fact]
    public void Lot_PROCESSING_To_COMPLETED_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Lot", "PROCESSING", "COMPLETED"));
    }

    [Fact]
    public void Lot_PROCESSING_To_ABORTED_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Lot", "PROCESSING", "ABORTED"));
    }

    [Fact]
    public void Lot_QUEUED_To_COMPLETED_IsNotAllowed()
    {
        Assert.False(_validator.IsTransitionAllowed("Lot", "QUEUED", "COMPLETED"));
    }

    #endregion

    #region Wafer State Transition Tests

    [Fact]
    public void Wafer_READY_To_PROCESSING_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Wafer", "READY", "PROCESSING"));
    }

    [Fact]
    public void Wafer_PROCESSING_To_PROCESSED_IsAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Wafer", "PROCESSING", "PROCESSED"));
    }

    [Fact]
    public void Wafer_READY_To_PROCESSED_IsNotAllowed()
    {
        Assert.False(_validator.IsTransitionAllowed("Wafer", "READY", "PROCESSED"));
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void InitialState_ToAnyState_IsAllowed()
    {
        // Empty or null from state should allow any transition
        Assert.True(_validator.IsTransitionAllowed("Equipment", "", "OFFLINE"));
        Assert.True(_validator.IsTransitionAllowed("Carrier", "", "ReadyToLoad"));
    }

    [Fact]
    public void SameState_IsAlwaysAllowed()
    {
        Assert.True(_validator.IsTransitionAllowed("Equipment", "IDLE", "IDLE"));
        Assert.True(_validator.IsTransitionAllowed("Carrier", "InService", "InService"));
    }

    [Fact]
    public void GetAllowedTransitions_ReturnsCorrectStates()
    {
        var allowed = _validator.GetAllowedTransitions("Equipment", "IDLE").ToList();

        Assert.Contains("EXECUTING", allowed);
        Assert.Contains("ALARM", allowed);
        Assert.Contains("OFFLINE", allowed);
    }

    #endregion
}
