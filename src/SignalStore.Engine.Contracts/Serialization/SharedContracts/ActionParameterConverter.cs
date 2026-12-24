using SignalStore.Contracts.Actions;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class ActionParameterConverter : ImmutableContractCopier<ActionParameter>, IConverter<ActionParameter, SerializedActionParameter>
{
    public ActionParameter ConvertFromSurrogate(in SerializedActionParameter surrogate) => new(surrogate.Name, surrogate.Type);

    public SerializedActionParameter ConvertToSurrogate(in ActionParameter value) => new(value.Name, value.Type);
}

[GenerateSerializer]
public readonly record struct SerializedActionParameter([property: Id(0)] ActionParameterName Name, [property: Id(1)] ActionParameterType Type);
