using ElsaStateMachine.Core.StateMachines.E40_ProcessJob;
using ElsaStateMachine.Core.StateMachines.E94_ControlJob;
using Xunit;
using Stateless;

namespace ElsaStateMachine.Tests;

public class JobStateMachineTests
{
    // --- E94 Control Job Tests ---

    [Fact]
    public void CJ_Should_Be_Queued_Initially()
    {
        var sm = new ControlJobStateMachine();
        Assert.Equal(E94State.Queued, sm.CurrentState);
    }

    [Fact]
    public void CJ_Should_Select_Then_Run()
    {
        var sm = new ControlJobStateMachine();
        
        // Queued -> Select -> Selected
        sm.Fire(E94Trigger.Select);
        Assert.Equal(E94State.Selected, sm.CurrentState);
        
        // Selected -> Start -> Executing
        sm.Fire(E94Trigger.Start);
        Assert.Equal(E94State.Executing, sm.CurrentState);
    }
    
    [Fact]
    public void CJ_Should_Pause_And_Resume()
    {
        var sm = new ControlJobStateMachine(E94State.Executing);
        
        sm.Fire(E94Trigger.Pause);
        Assert.Equal(E94State.Paused, sm.CurrentState);
        
        sm.Fire(E94Trigger.Resume);
        Assert.Equal(E94State.Executing, sm.CurrentState);
    }

    // --- E40 Process Job Tests ---

    [Fact]
    public void PJ_Happy_Path()
    {
        var sm = new ProcessJobStateMachine();
        Assert.Equal(E40State.Creating, sm.CurrentState);
        
        sm.Fire(E40Trigger.DefineOK);
        Assert.Equal(E40State.DefinitionComplete, sm.CurrentState);
        
        sm.Fire(E40Trigger.Queue);
        Assert.Equal(E40State.Queued, sm.CurrentState);
        
        sm.Fire(E40Trigger.StartSetup);
        Assert.Equal(E40State.SettingUp, sm.CurrentState);
        
        sm.Fire(E40Trigger.SetupComplete);
        Assert.Equal(E40State.Processing, sm.CurrentState);
        
        sm.Fire(E40Trigger.Complete);
        Assert.Equal(E40State.ProcessComplete, sm.CurrentState);
    }
}
