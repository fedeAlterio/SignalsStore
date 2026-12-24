using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class ScriptPreparationsReleasedUnlessHandedOut<TRequest, TCompilation> : IDisposable
    where TRequest : notnull
    where TCompilation : class, IDisposable
{
    readonly Dictionary<TRequest, ScriptPreparation<TCompilation>> _preparationsByRequest = new();
    bool _areHandedOut;

    public bool HasAPreparationFor(TRequest request) => _preparationsByRequest.ContainsKey(request);

    public void Add(TRequest request, ScriptPreparation<TCompilation> preparation) => _preparationsByRequest[request] = preparation;

    public ScriptPreparation<TCompilation>[] HandOutInRequestOrder(IReadOnlyList<TRequest> requests)
    {
        var preparations = requests.InRequestOrderWithOneHolderPerRequest(_preparationsByRequest);
        _areHandedOut = true;
        return preparations;
    }

    public void Dispose()
    {
        if (!_areHandedOut)
        {
            ScriptPreparationHelpers.ReleaseTheLeasesOf(_preparationsByRequest.Values);
        }
    }
}
