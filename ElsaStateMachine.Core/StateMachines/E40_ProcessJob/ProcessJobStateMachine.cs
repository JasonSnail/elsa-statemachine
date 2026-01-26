using ElsaStateMachine.Core.StateMachines.Base;
using Stateless;

namespace ElsaStateMachine.Core.StateMachines.E40_ProcessJob;

public class ProcessJobStateMachine : SemiStateMachineBase<E40State, E40Trigger>
{
    public ProcessJobStateMachine(E40State initialState = E40State.Creating) : base(initialState)
    {
    }

    protected override void ConfigureStateMachine()
    {
        // 1. Lifecycle Start
        _machine.Configure(E40State.Creating)
            .Permit(E40Trigger.DefineOK, E40State.DefinitionComplete);
            
        _machine.Configure(E40State.DefinitionComplete)
            .Permit(E40Trigger.Queue, E40State.Queued);
            
        // 2. Execution Flow
        _machine.Configure(E40State.Queued)
            .Permit(E40Trigger.StartSetup, E40State.SettingUp)
            .Permit(E40Trigger.Abort, E40State.Aborting)
            .Permit(E40Trigger.Stop, E40State.Stopping);
            
        _machine.Configure(E40State.SettingUp)
            .Permit(E40Trigger.SetupComplete, E40State.Processing)
            .Permit(E40Trigger.Abort, E40State.Aborting)
            .Permit(E40Trigger.Stop, E40State.Stopping);
            
        _machine.Configure(E40State.Processing)
            .Permit(E40Trigger.Complete, E40State.ProcessComplete)
            .Permit(E40Trigger.Pause, E40State.Pausing)
            .Permit(E40Trigger.Stop, E40State.Stopping)
            .Permit(E40Trigger.Abort, E40State.Aborting);

        // 3. Pause / Resume Logic
        _machine.Configure(E40State.Pausing)
            .Permit(E40Trigger.PauseCompleted, E40State.Paused)
            .Permit(E40Trigger.Abort, E40State.Aborting);

        _machine.Configure(E40State.Paused)
            .Permit(E40Trigger.Resume, E40State.Processing) // Resume to Processing usually
            .Permit(E40Trigger.Stop, E40State.Stopping)
            .Permit(E40Trigger.Abort, E40State.Aborting);

        // 4. Termination
        _machine.Configure(E40State.Stopping)
            .Permit(E40Trigger.StopCompleted, E40State.Stopped)
            .Permit(E40Trigger.Abort, E40State.Aborting);

        _machine.Configure(E40State.Aborting)
            .Permit(E40Trigger.AbortCompleted, E40State.Aborted);
    }
}
