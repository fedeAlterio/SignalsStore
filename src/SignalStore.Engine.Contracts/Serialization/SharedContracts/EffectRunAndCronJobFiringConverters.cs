using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class NoEffectRunYetConverter : MemberlessContractConverter<NoEffectRunYet>;

[RegisterConverter, RegisterCopier]
public sealed class NoCronJobFiringYetConverter : MemberlessContractConverter<NoCronJobFiringYet>;

[RegisterConverter, RegisterCopier]
public sealed class LastCronJobFiringConverter() : OneMemberContractConverter<LastCronJobFiring, DateTimeOffset>(static firing => firing.FiredAt, static firedAt => new LastCronJobFiring(firedAt));

[RegisterConverter, RegisterCopier]
public sealed class EffectRunHistoryConverter : ImmutableContractCopier<EffectRunHistory>, IConverter<EffectRunHistory, SerializedEffectRunHistory>
{
    public EffectRunHistory ConvertFromSurrogate(in SerializedEffectRunHistory surrogate) => new(surrogate.LastRunAt, surrogate.RunCount);

    public SerializedEffectRunHistory ConvertToSurrogate(in EffectRunHistory value) => new(value.LastRunAt, value.RunCount);
}

[GenerateSerializer]
public readonly record struct SerializedEffectRunHistory([property: Id(0)] DateTimeOffset LastRunAt, [property: Id(1)] int RunCount);
