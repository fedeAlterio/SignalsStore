using R3;
using SignalsDotnet;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class EffectVariableFollower : IDisposable
{
    readonly SingleAssignmentDisposable _dependencyTracking = new();
    EffectFollowerState _state = EffectFollowerState.WaitingForItsFirstValues;

    EffectVariableFollower(SpaceVariableSignalModel variable, EffectSpaceVariable effect, Action<EffectVariableFollower> registerBeforeTheFirstRun, Action<EffectVariableFollower> whenTheDependenciesChange)
    {
        Variable = variable;
        EffectVariable = effect;
        registerBeforeTheFirstRun(this);
        _dependencyTracking.Disposable = new Effect(() => whenTheDependenciesChange(this), EffectKind.SideEffect);
    }

    public SpaceVariableSignalModel Variable { get; }

    public EffectSpaceVariable EffectVariable { get; }

    public bool IsWaitingForItsFirstValues => _state == EffectFollowerState.WaitingForItsFirstValues;

    public bool IsResumingAMissedRunAtTheDeadline => _state == EffectFollowerState.ResumingAMissedRunAtTheDeadline;

    public bool IsRunningAsynchronously => _state == EffectFollowerState.RunningAsynchronously;

    public bool IsStopped => _state == EffectFollowerState.Stopped;

    public static void RegisterThenStartFollowing(SpaceVariableSignalModel variable, EffectSpaceVariable effect, Action<EffectVariableFollower> register, Action<EffectVariableFollower> whenTheDependenciesChange) =>
        _ = new EffectVariableFollower(variable, effect, register, whenTheDependenciesChange);

    public void ResumeAMissedRunAtTheDeadline() => _state = EffectFollowerState.ResumingAMissedRunAtTheDeadline;

    public void StartAnAsynchronousRun() => _state = EffectFollowerState.RunningAsynchronously;

    public void FollowTheChanges()
    {
        if (!IsStopped)
        {
            _state = EffectFollowerState.FollowingTheChanges;
        }
    }

    public void Dispose()
    {
        _state = EffectFollowerState.Stopped;
        _dependencyTracking.Dispose();
        EffectVariable.Dispose();
    }
}
