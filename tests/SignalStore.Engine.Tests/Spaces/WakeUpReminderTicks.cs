using Orleans.Runtime;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.WakeUp;

namespace SignalStore.Engine.Tests.Spaces;

public static class WakeUpReminderTicks
{
    public static Task TickTheWakeUpReminder(this SpaceGrain space) =>
        space.ReceiveReminder(SpaceWakeUpReminder.Name, new TickStatus(DateTime.UtcNow, TimeSpan.FromMinutes(1), DateTime.UtcNow));
}
