namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

public abstract class MemberlessContractConverter<TContract> : ImmutableContractCopier<TContract>, IConverter<TContract, NoSerializedMembers> where TContract : class, new()
{
    static readonly TContract Instance = new();

    public TContract ConvertFromSurrogate(in NoSerializedMembers surrogate) => Instance;

    public NoSerializedMembers ConvertToSurrogate(in TContract value) => default;
}

[GenerateSerializer]
public readonly record struct NoSerializedMembers;
