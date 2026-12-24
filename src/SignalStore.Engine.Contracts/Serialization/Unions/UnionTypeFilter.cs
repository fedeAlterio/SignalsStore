using Orleans.Serialization;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public sealed class UnionTypeFilter : ITypeFilter
{
    public bool? IsTypeAllowed(Type type) =>
        type.IsUnionType || type.IsGenericTypeClosedOverAUnion ? true : null;
}
