using SignalStore.Contracts.Validation;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation.Helpers;

public static class ScriptPreparationHelpers
{
    public static bool CompilesWithoutError<TCompilation>(Func<Lease<TCompilation>> compile) where TCompilation : class, IDisposable
    {
        try
        {
            using var compilation = compile();
            return true;
        }
        catch (SignalStoreValidationException)
        {
            return false;
        }
    }

    public static void ReleaseTheLeasesOf<TCompilation>(IEnumerable<ScriptPreparation<TCompilation>> preparations) where TCompilation : class, IDisposable
    {
        foreach (var preparation in preparations)
        {
            if (preparation.Value is PreparedScript<TCompilation> prepared)
            {
                prepared.Compilation.Dispose();
            }
        }
    }

    public static ScriptPreparation<TCompilation>[] InRequestOrderWithOneHolderPerRequest<TRequest, TCompilation>(this IReadOnlyList<TRequest> requests, IReadOnlyDictionary<TRequest, ScriptPreparation<TCompilation>> preparationsByRequest)
        where TRequest : notnull
        where TCompilation : class, IDisposable
    {
        var handedOut = new HashSet<TRequest>();
        return [.. requests.Select(request => handedOut.Add(request) ? preparationsByRequest[request] : AnotherHolderOf(preparationsByRequest[request]))];
    }

    static ScriptPreparation<TCompilation> AnotherHolderOf<TCompilation>(ScriptPreparation<TCompilation> preparation) where TCompilation : class, IDisposable => preparation.Value switch
    {
        PreparedScript<TCompilation> prepared => new PreparedScript<TCompilation>(prepared.Compilation.Retain()),
        ScriptThatDoesNotCompile rejected => rejected,
        _ => throw new ArgumentOutOfRangeException(nameof(preparation))
    };
}
