namespace ElsaStateMachine.Core.StateMachines.E40_ProcessJob;

public enum E40State
{
    // 1. Definition
    Creating,
    DefinitionComplete,
    
    // 2. Execution
    Queued,
    SettingUp,
    Processing,
    ProcessComplete,
    
    // 3. Pause
    Pausing,
    Paused,
    
    // 4. Abnormal
    Stopping,
    Aborting,
    Stopped,
    Aborted
}

public enum E40Trigger
{
    Create,
    DefineOK,
    Queue,
    StartSetup,
    StartProcessing,
    Complete,
    
    // Control
    Pause,
    Resume,
    Stop,
    Abort,
    
    // Internal
    SetupComplete,
    PauseCompleted,
    StopCompleted,
    AbortCompleted
}
