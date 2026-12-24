using Orleans.Serialization.Codecs;
using Orleans.Serialization.Serializers;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public sealed class UnionCodecSpecialization(ICodecProvider codecProvider) : ISpecializableCodec
{
    public bool IsSupportedType(Type type) => type.IsUnionType;

    public IFieldCodec GetSpecializedCodec(Type type)
    {
        type.RejectCasesThatLoseTheirTypeWhenSerializedAsObject();
        return (IFieldCodec)Activator.CreateInstance(typeof(UnionFieldCodec<>).MakeGenericType(type), codecProvider.GetCodec<object>())!;
    }
}
