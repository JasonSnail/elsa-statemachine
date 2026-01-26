namespace ElsaStateMachine.Core.StateMachines.E9_Equip;

public enum E9State
{
    // Operational
    Idle,
    Setup,
    Ready,
    Executing,
    Pause,
    
    // Non-Operational
    Maintenance,
    Fault
}

public enum E9Trigger
{
    Start,
    Stop,
    Abort,
    Pause,
    Resume,
    FaultDetected,
    ClearFault,
    MaintenanceRequest,
    MaintenanceComplete
}
