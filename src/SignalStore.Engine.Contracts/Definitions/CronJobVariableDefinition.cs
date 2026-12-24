using SignalStore.Contracts.Definitions;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record CronJobVariableDefinition([property: Id(0)] CronExpressionText Expression, [property: Id(1)] CronRecovery Recovery);
