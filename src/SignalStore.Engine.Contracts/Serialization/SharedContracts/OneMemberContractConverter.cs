namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

public abstract class OneMemberContractConverter<TContract, TMember>(Func<TContract, TMember> readTheMember, Func<TMember, TContract> create)
    : ImmutableContractCopier<TContract>, IConverter<TContract, OneSerializedMember<TMember>>
{
    public TContract ConvertFromSurrogate(in OneSerializedMember<TMember> surrogate) => create(surrogate.Member);

    public OneSerializedMember<TMember> ConvertToSurrogate(in TContract value) => new(readTheMember(value));
}

[GenerateSerializer]
public readonly record struct OneSerializedMember<TMember>([property: Id(0)] TMember Member);
