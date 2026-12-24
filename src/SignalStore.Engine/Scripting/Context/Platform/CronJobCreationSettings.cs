using SignalStore.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class CronJobCreationSettings
{
    public required string Expression { get; init; }

    public CronRecovery Recovery { get; init; } = CronRecovery.SkipMissed;

    public string Description { get; init; } = "";

    public IReadOnlyList<string> Tags { get; init; } = [];
}
