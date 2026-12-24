using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.CronJobs;
using SignalStore.Engine.Spaces.Effects;

namespace SignalStore.Engine.Spaces.Model;

public union SpaceVariableKind(PlainSpaceVariable, ComputedSpaceVariable, EffectSpaceVariable, CronJobSpaceVariable);

public sealed record PlainSpaceVariable(PlainVariableDefinition Definition);
