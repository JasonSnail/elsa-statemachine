namespace ElsaStateMachine.Core.StateMachines.E87_Carrier;

public enum E87State
{
    // 1. Instantiation (Not Associated)
    Instantiated,       // Initial state
    AtPort,             // Arrived at port
    
    // 2. ID Verification (Associated)
    IdNotRead,
    WaitingForHostId,
    IdVerification,
    
    // 3. Slot Map Verification
    SlotMapVerification,
    
    // 4. Processing (Occupied)
    NotAccessed,        // Associated but not yet accessed
    InAccess,           // Processing wafers
    CarrierComplete,    // Done
    
    // 5. Unload
    ReadyToUnload,
    UnloadComplete      // Removed from port
}

public enum E87Trigger
{
    CarrierArrived,
    IdRead,
    HostIdReceived,
    VerificationOK,
    VerificationFailed,
    SlotMapRead,
    Bind,
    
    // Access
    CarrierApproach,
    ProceedWithCarrier,
    CarrierProcessingComplete,
    
    // Unload
    UnloadRequest,
    CarrierRemoved,
    
    // Global
    CancelCarrier,
    Abort
}

// 平行狀態：Access Mode
public enum E87AccessMode
{
    Manual,
    Auto
}

public enum E87AccessTrigger
{
    SwitchToManual,
    SwitchToAuto
}
