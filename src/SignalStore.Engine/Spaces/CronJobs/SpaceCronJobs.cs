using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Spaces.CronJobs.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.CronJobs;

public sealed class SpaceCronJobs : IDisposable
{
    readonly SpaceSignalModel _space;
    readonly TimeProvider _timeProvider;
    readonly SpaceValuesSaveSchedule _saveSchedule;
    readonly SpaceWakeUpReasonSwitch _cronJobsToFire;
    readonly Dictionary<VariablePath, CronJobSpaceVariable> _followedCronJobsByPath = new();
    readonly DueInstantsByKey<VariablePath> _nextOccurrencesByCronJobPath;

    public SpaceCronJobs(IGrainBase grain, SpaceSignalModel space, TimeProvider timeProvider, SpaceValuesSaveSchedule saveSchedule, SpaceWakeUpReasonSwitch cronJobsToFire)
    {
        _space = space;
        _timeProvider = timeProvider;
        _saveSchedule = saveSchedule;
        _cronJobsToFire = cronJobsToFire;
        _nextOccurrencesByCronJobPath = new DueInstantsByKey<VariablePath>(grain, timeProvider, FireTheCronJobsWhoseOccurrenceIsReached);
    }

    public void RecoverTheOccurrencesMissedWhileTheSpaceWasAsleep(IEnumerable<SpaceVariableSignalModel> variables)
    {
        var now = _timeProvider.GetUtcNow();
        using (Signal.BatchScope())
        {
            foreach (var variable in variables)
            {
                if (variable.Kind.Value is CronJobSpaceVariable cronJob && cronJob.OccurrenceMissedWhileTheSpaceWasAsleep(variable.ValueChangedAtWithoutTrackingIt(), now) is { } missed)
                {
                    Fire(variable, cronJob, missed, now);
                }
            }
        }
    }

    public void StartFollowingEveryCronJob(IEnumerable<SpaceVariableSignalModel> variables)
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var variable in variables)
        {
            if (variable.Kind.Value is CronJobSpaceVariable cronJob)
            {
                _followedCronJobsByPath[variable.Path] = cronJob;
                _nextOccurrencesByCronJobPath.Schedule(variable.Path, cronJob.Definition.Expression.NextOccurrenceAfter(now));
            }
        }

        TellWhetherSomeCronJobIsFollowed();
    }

    public void StopFollowing(VariablePath path)
    {
        _nextOccurrencesByCronJobPath.Cancel(path);
        _followedCronJobsByPath.Remove(path);
        TellWhetherSomeCronJobIsFollowed();
    }

    public void Dispose()
    {
        _nextOccurrencesByCronJobPath.Dispose();
        _followedCronJobsByPath.Clear();
    }

    async Task FireTheCronJobsWhoseOccurrenceIsReached(IReadOnlyList<ReachedDueInstant<VariablePath>> reachedOccurrences)
    {
        var now = _timeProvider.GetUtcNow();
        using (Signal.BatchScope())
        {
            foreach (var (path, occurrence) in reachedOccurrences)
            {
                FireIfItIsStillFollowed(path, occurrence, now);
            }
        }

        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
    }

    void FireIfItIsStillFollowed(VariablePath path, DateTimeOffset occurrence, DateTimeOffset now)
    {
        if (!_followedCronJobsByPath.TryGetValue(path, out var cronJob))
        {
            return;
        }

        if (!cronJob.HasFired(occurrence))
        {
            Fire(_space.FindVariable(path)!, cronJob, occurrence, now);
        }

        _nextOccurrencesByCronJobPath.Schedule(path, cronJob.Definition.Expression.NextOccurrenceAfter(now));
    }

    void Fire(SpaceVariableSignalModel variable, CronJobSpaceVariable cronJob, DateTimeOffset occurrence, DateTimeOffset now)
    {
        cronJob.RecordTheFiredOccurrence(occurrence);
        variable.ReplaceTheValueIfItDiffers(new CronJobFiringsValue(new LastCronJobFiring(now)), now);
        _saveSchedule.MarkStale(variable.Path);
    }

    void TellWhetherSomeCronJobIsFollowed() => _cronJobsToFire.KeepTheSpaceAwakeWhile(_followedCronJobsByPath.Count > 0);
}
