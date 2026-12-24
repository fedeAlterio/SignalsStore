using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Tools.Helpers;

public static class AsyncEnumerableFailureHelpers
{
    public static async IAsyncEnumerable<TElement> CallingWhenTheNextElementFails<TElement>(this IAsyncEnumerable<TElement> elements, Action<Exception> whenItFails, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var enumerator = elements.GetAsyncEnumerator(cancellationToken);
        while (await enumerator.MoveNextCallingWhenItFails(whenItFails))
        {
            yield return enumerator.Current;
        }
    }

    static async ValueTask<bool> MoveNextCallingWhenItFails<TElement>(this IAsyncEnumerator<TElement> enumerator, Action<Exception> whenItFails)
    {
        try
        {
            return await enumerator.MoveNextAsync();
        }
        catch (Exception failure)
        {
            whenItFails(failure);
            throw;
        }
    }
}
