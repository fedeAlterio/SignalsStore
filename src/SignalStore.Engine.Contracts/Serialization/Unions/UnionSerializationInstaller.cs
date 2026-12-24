using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using Orleans.Serialization.Cloning;
using Orleans.Serialization.Serializers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public static class UnionSerializationInstaller
{
    public static ISerializerBuilder AddUnionSerialization(this ISerializerBuilder builder)
    {
        builder.Services.AddSingleton<ISpecializableCodec, UnionCodecSpecialization>();
        builder.Services.AddSingleton<ISpecializableCopier, UnionCopierSpecialization>();
        builder.Services.AddSingleton<ITypeFilter, UnionTypeFilter>();
        return builder;
    }
}
