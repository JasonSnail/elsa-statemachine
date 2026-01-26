using ElsaStateMachine.Core.StateMachines.Base;
using Stateless;

namespace ElsaStateMachine.Core.StateMachines.E9_Equip;

public class E9EquipStateMachine : SemiStateMachineBase<E9State, E9Trigger>
{
    public E9EquipStateMachine(E9State initialState = E9State.Idle) : base(initialState)
    {
    }

    protected override void ConfigureStateMachine()
    {
        // 1. Idle / Ready flow
        _machine.Configure(E9State.Idle)
            .Permit(E9Trigger.Start, E9State.Setup)
            .Permit(E9Trigger.MaintenanceRequest, E9State.Maintenance)
            .Permit(E9Trigger.FaultDetected, E9State.Fault);

        _machine.Configure(E9State.Setup)
            .Permit(E9Trigger.Start, E9State.Ready) // Setup complete -> Ready
            .Permit(E9Trigger.Stop, E9State.Idle);

        _machine.Configure(E9State.Ready)
            .Permit(E9Trigger.Start, E9State.Executing)
            .Permit(E9Trigger.Stop, E9State.Idle);

        // 2. Execution
        _machine.Configure(E9State.Executing)
            .Permit(E9Trigger.Stop, E9State.Ready) // Stop -> Ready (or Idle)
            .Permit(E9Trigger.Abort, E9State.Idle) // Abort -> Idle
            .Permit(E9Trigger.Pause, E9State.Pause)
            .Permit(E9Trigger.FaultDetected, E9State.Fault);

        _machine.Configure(E9State.Pause)
            .Permit(E9Trigger.Resume, E9State.Executing)
            .Permit(E9Trigger.Abort, E9State.Idle);

        // 3. Exception Handling
        _machine.Configure(E9State.Fault)
            .Permit(E9Trigger.ClearFault, E9State.Idle);
            
        _machine.Configure(E9State.Maintenance)
            .Permit(E9Trigger.MaintenanceComplete, E9State.Idle);
    }
}
