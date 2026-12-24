namespace SignalStore.Engine.Spaces.WakeUp;

public union WakeUpReminderState(WakeUpReminderNotRegistered, WakeUpReminderRegistered, WakeUpReminderLeftByAnEarlierActivation);

public sealed record WakeUpReminderNotRegistered
{
    public static WakeUpReminderNotRegistered Instance { get; } = new();
}

public sealed record WakeUpReminderRegistered(IGrainReminder Reminder);

public sealed record WakeUpReminderLeftByAnEarlierActivation
{
    public static WakeUpReminderLeftByAnEarlierActivation Instance { get; } = new();
}
