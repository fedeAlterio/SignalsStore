using Orleans.Serialization.Cloning;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public sealed class UnionCopierSpecialization : ISpecializableCopier
{
    public bool IsSupportedType(Type type) => type.IsUnionType;

    public IDeepCopier GetSpecializedCopier(Type type) =>
        (IDeepCopier)Activator.CreateInstance(typeof(UnionDeepCopier<>).MakeGenericType(type))!;
}
