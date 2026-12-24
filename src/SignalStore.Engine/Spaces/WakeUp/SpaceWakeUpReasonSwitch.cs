namespace SignalStore.Engine.Spaces.WakeUp;

public sealed class SpaceWakeUpReasonSwitch(Action<bool> tellTheReminderWhetherThisReasonNeedsTheSpaceAwake)
{
    SpaceWakeUpReasonPosition _lastToldPosition = SpaceWakeUpReasonPosition.NotToldYet;

    public void KeepTheSpaceAwakeWhile(bool isNeeded)
    {
        var position = isNeeded ? SpaceWakeUpReasonPosition.KeepsTheSpaceAwake : SpaceWakeUpReasonPosition.LetsTheSpaceSleep;
        if (position == _lastToldPosition)
        {
            return;
        }

        _lastToldPosition = position;
        tellTheReminderWhetherThisReasonNeedsTheSpaceAwake(isNeeded);
    }

    enum SpaceWakeUpReasonPosition
    {
        NotToldYet,
        KeepsTheSpaceAwake,
        LetsTheSpaceSleep
    }
}
