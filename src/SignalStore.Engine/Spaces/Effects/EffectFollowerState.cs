namespace SignalStore.Engine.Spaces.Effects;

public enum EffectFollowerState
{
    WaitingForItsFirstValues,
    ResumingAMissedRunAtTheDeadline,
    FollowingTheChanges,
    RunningAsynchronously,
    Stopped
}
