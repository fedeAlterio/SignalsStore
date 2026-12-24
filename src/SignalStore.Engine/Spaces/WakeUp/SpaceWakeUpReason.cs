namespace SignalStore.Engine.Spaces.WakeUp;

public enum SpaceWakeUpReason
{
    EffectsWaitingToRun,
    CronJobs,
    MessagesToOtherPartitions,
    TreePathsToIndex
}
