using ElsaStateMachine.Core.StateMachines.E90_Substrate;
using Xunit;
using Stateless;

namespace ElsaStateMachine.Tests;

public class WaferStateMachineTests
{
    [Fact]
    public void Wafer_Should_Start_AtSource()
    {
        var sm = new SubstrateStateMachine();
        Assert.Equal(E90State.AtSource, sm.CurrentState);
    }
    
    [Fact]
    public void Wafer_Happy_Path_Processing()
    {
        var sm = new SubstrateStateMachine();
        
        // AtSource -> Transfer In -> AtWork
        sm.Fire(E90Trigger.TransferIn);
        Assert.Equal(E90State.AtWork, sm.CurrentState);
        
        // AtWork -> Start -> Processing
        sm.Fire(E90Trigger.StartProcess);
        Assert.Equal(E90State.Processing, sm.CurrentState);
        
        // Processing -> Complete -> Processed
        sm.Fire(E90Trigger.CompleteProcess);
        Assert.Equal(E90State.Processed, sm.CurrentState);
        
        // Processed -> Transfer Out -> AtDestination
        sm.Fire(E90Trigger.TransferOut);
        Assert.Equal(E90State.AtDestination, sm.CurrentState);
    }
    
    [Fact]
    public void Wafer_Invalid_Transition_Should_Throw()
    {
        var sm = new SubstrateStateMachine(E90State.AtSource);
        
        // Cannot complete process if not processing
        Assert.Throws<InvalidOperationException>(() => sm.Fire(E90Trigger.CompleteProcess));
    }
}
