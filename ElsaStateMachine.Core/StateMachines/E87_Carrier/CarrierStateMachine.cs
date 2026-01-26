using ElsaStateMachine.Core.StateMachines.Base;
using Stateless;

namespace ElsaStateMachine.Core.StateMachines.E87_Carrier;

public class CarrierStateMachine : SemiStateMachineBase<E87State, E87Trigger>
{
    // Access Mode 平行狀態 (為了簡化，作為屬性處理)
    public E87AccessMode AccessMode { get; private set; } = E87AccessMode.Manual;

    public CarrierStateMachine(E87State initialState = E87State.Instantiated) : base(initialState)
    {
    }

    public void SetAccessMode(E87AccessMode mode)
    {
        // 只有特定狀態允許切換模式 (這也是規則之一)
        // 例如：InAccess 期間通常不允許切到 Manual
        if (CurrentState == E87State.InAccess && mode == E87AccessMode.Manual)
        {
            throw new InvalidOperationException("Cannot switch to Manual mode while Carrier is InAccess.");
        }
        AccessMode = mode;
    }

    protected override void ConfigureStateMachine()
    {
        // 1. Initial Arrival
        _machine.Configure(E87State.Instantiated)
            .Permit(E87Trigger.CarrierArrived, E87State.AtPort);

        // 2. ID Processing
        _machine.Configure(E87State.AtPort)
            .Permit(E87Trigger.IdRead, E87State.IdVerification);

        _machine.Configure(E87State.IdVerification)
            .Permit(E87Trigger.VerificationOK, E87State.SlotMapVerification)
            .Permit(E87Trigger.Bind, E87State.SlotMapVerification) // Treat Bind as VerificationOK
            .Permit(E87Trigger.VerificationFailed, E87State.IdNotRead);
            
        // 3. Slot Map & Bond
        _machine.Configure(E87State.SlotMapVerification)
            .Permit(E87Trigger.SlotMapRead, E87State.NotAccessed);
            
        // 4. Processing Start (Critical transition)
        // 只有在 Auto 模式下才允許 Proceed
        _machine.Configure(E87State.NotAccessed)
            .PermitIf(E87Trigger.ProceedWithCarrier, E87State.InAccess, () => AccessMode == E87AccessMode.Auto)
            .Permit(E87Trigger.CancelCarrier, E87State.ReadyToUnload); // Cancel anytime
            
        // 5. In Processing
        _machine.Configure(E87State.InAccess)
            .Permit(E87Trigger.CarrierProcessingComplete, E87State.CarrierComplete)
            .Permit(E87Trigger.Abort, E87State.ReadyToUnload); // Abort -> Unload
            
        // 6. Completion
        _machine.Configure(E87State.CarrierComplete)
            .Permit(E87Trigger.UnloadRequest, E87State.ReadyToUnload);
            
        // 7. Unload
        _machine.Configure(E87State.ReadyToUnload)
            .Permit(E87Trigger.CarrierRemoved, E87State.UnloadComplete);
            
        // 8. Global Cancel (Simplified)
        // 在真實 E87 中，CancelCarrier 有更複雜的條件，這裡簡化為通用轉換
        // Note: Stateless allows configuring triggers for multiple states by iteration if needed
    }
}
