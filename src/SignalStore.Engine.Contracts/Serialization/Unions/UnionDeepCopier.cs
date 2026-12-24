using System.Runtime.CompilerServices;
using Orleans.Serialization.Cloning;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public sealed class UnionDeepCopier<TUnion> : IDeepCopier<TUnion> where TUnion : struct, IUnion
{
    public TUnion DeepCopy(TUnion input, CopyContext context)
    {
        var unionCase = input.Value;
        var copiedCase = context.DeepCopy(unionCase);
        return ReferenceEquals(unionCase, copiedCase) ? input : copiedCase.ToUnion<TUnion>();
    }
}
