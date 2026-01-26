using ElsaStateMachine.Core.StateMachines.Base;
using Stateless;

namespace ElsaStateMachine.Core.StateMachines.E90_Substrate;

public class SubstrateStateMachine : SemiStateMachineBase<E90State, E90Trigger>
{
    public SubstrateStateMachine(E90State initialState = E90State.AtSource) : base(initialState)
    {
    }

    protected override void ConfigureStateMachine()
    {
        // 1. Enter Work Zone
        _machine.Configure(E90State.AtSource)
            .Permit(E90Trigger.TransferIn, E90State.AtWork);
            
        // 2. Processing Cycle
        _machine.Configure(E90State.AtWork)
            .Permit(E90Trigger.StartProcess, E90State.Processing)
            .Permit(E90Trigger.TransferOut, E90State.AtDestination); // Direct pass-through if needed?
            
        _machine.Configure(E90State.Processing)
            .Permit(E90Trigger.CompleteProcess, E90State.Processed)
            .Permit(E90Trigger.Abort, E90State.Aborted)
            .Permit(E90Trigger.Stop, E90State.Stopped);
            
        _machine.Configure(E90State.Processed)
            .Permit(E90Trigger.TransferOut, E90State.AtDestination);

        // 3. Exit
        _machine.Configure(E90State.AtDestination)
             .Ignore(E90Trigger.TransferOut); // Already there
    }
}
