using ElsaStateMachine.Core.StateMachines.Base;
using Stateless;

namespace ElsaStateMachine.Core.StateMachines.E94_ControlJob;

public class ControlJobStateMachine : SemiStateMachineBase<E94State, E94Trigger>
{
    public ControlJobStateMachine(E94State initialState = E94State.Queued) : base(initialState)
    {
    }

    protected override void ConfigureStateMachine()
    {
        _machine.Configure(E94State.Queued)
            .Permit(E94Trigger.Select, E94State.Selected)
            .Permit(E94Trigger.Stop, E94State.Stopped);
            
        _machine.Configure(E94State.Selected)
            .Permit(E94Trigger.Deselect, E94State.Queued)
            .Permit(E94Trigger.Start, E94State.Executing)
            .Permit(E94Trigger.Stop, E94State.Stopped);
            
        _machine.Configure(E94State.Executing)
            .Permit(E94Trigger.Pause, E94State.Paused)
            .Permit(E94Trigger.Complete, E94State.Completed)
            .Permit(E94Trigger.Stop, E94State.Stopped)
            .Permit(E94Trigger.Abort, E94State.Completed);
            
        _machine.Configure(E94State.Paused)
            .Permit(E94Trigger.Resume, E94State.Executing)
            .Permit(E94Trigger.Stop, E94State.Stopped);

        // Stopped is a terminal state
        _machine.Configure(E94State.Stopped)
            .Ignore(E94Trigger.Stop); // Already stopped
    }
}
