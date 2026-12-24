using System.Diagnostics.CodeAnalysis;
using Orleans.Serialization.Cloning;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

public abstract class ImmutableContractCopier<TContract> : IDeepCopier<TContract>, IOptionalDeepCopier
{
    public bool IsShallowCopyable() => true;

    [return: NotNullIfNotNull(nameof(input))]
    public TContract? DeepCopy(TContract? input, CopyContext context) => input;
}
