namespace ElsaStateMachine.Core.StateMachines.E94_ControlJob;

public enum E94State
{
    Queued,
    Selected,
    Executing,
    Paused,
    Stopped,
    Completed
}

public enum E94Trigger
{
    Select,
    Deselect,
    Start,
    Pause,
    Resume,
    Stop,
    Abort,
    Complete
}
