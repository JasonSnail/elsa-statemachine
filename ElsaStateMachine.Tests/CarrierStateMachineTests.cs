using ElsaStateMachine.Core.StateMachines.E87_Carrier;
using Xunit;
using Stateless;

namespace ElsaStateMachine.Tests;

public class CarrierStateMachineTests
{
    [Fact]
    public void Should_Transition_To_AtPort_On_Arrival()
    {
        var sm = new CarrierStateMachine();
        Assert.Equal(E87State.Instantiated, sm.CurrentState);

        sm.Fire(E87Trigger.CarrierArrived);
        Assert.Equal(E87State.AtPort, sm.CurrentState);
    }

    [Fact]
    public void Should_Fail_To_Proceed_If_Manual_Mode()
    {
        // Arrange: Move to NotAccessed
        var sm = new CarrierStateMachine(E87State.NotAccessed);
        sm.SetAccessMode(E87AccessMode.Manual);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sm.Fire(E87Trigger.ProceedWithCarrier));
    }

    [Fact]
    public void Should_Proceed_If_Auto_Mode()
    {
        // Arrange
        var sm = new CarrierStateMachine(E87State.NotAccessed);
        sm.SetAccessMode(E87AccessMode.Auto);

        // Act
        sm.Fire(E87Trigger.ProceedWithCarrier);

        // Assert
        Assert.Equal(E87State.InAccess, sm.CurrentState);
    }

    [Fact]
    public void Full_Happy_Path_Scenario()
    {
        var sm = new CarrierStateMachine();
        
        // 1. Arrival
        sm.Fire(E87Trigger.CarrierArrived);
        Assert.Equal(E87State.AtPort, sm.CurrentState);

        // 2. ID Read
        sm.Fire(E87Trigger.IdRead);
        Assert.Equal(E87State.IdVerification, sm.CurrentState);

        // 3. Bind (Verification OK)
        sm.Fire(E87Trigger.Bind);
        Assert.Equal(E87State.SlotMapVerification, sm.CurrentState);

        // 4. Slot Map
        sm.Fire(E87Trigger.SlotMapRead);
        Assert.Equal(E87State.NotAccessed, sm.CurrentState);

        // 5. Switch to Auto
        sm.SetAccessMode(E87AccessMode.Auto);

        // 6. Proceed
        sm.Fire(E87Trigger.ProceedWithCarrier);
        Assert.Equal(E87State.InAccess, sm.CurrentState);

        // 7. Complete
        sm.Fire(E87Trigger.CarrierProcessingComplete);
        Assert.Equal(E87State.CarrierComplete, sm.CurrentState);

        // 8. Unload
        sm.Fire(E87Trigger.UnloadRequest);
        Assert.Equal(E87State.ReadyToUnload, sm.CurrentState);
    }
}
