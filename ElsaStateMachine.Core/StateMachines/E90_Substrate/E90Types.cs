namespace ElsaStateMachine.Core.StateMachines.E90_Substrate;

public enum E90State
{
    // Location States
    AtSource,
    AtWork,
    AtDestination,
    
    // Processing States (Sub-states of AtWork usually, or parallel)
    // Simplified flat hierarchy for now
    WaitingForProcess,
    Processing,
    Processed,
    NeedProcessing, 
    Aborted,
    Stopped
}

public enum E90Trigger
{
    TransferIn,   // To Work
    StartProcess,
    CompleteProcess,
    TransferOut,  // To Dest
    
    // Exceptions
    Abort,
    Stop
}
