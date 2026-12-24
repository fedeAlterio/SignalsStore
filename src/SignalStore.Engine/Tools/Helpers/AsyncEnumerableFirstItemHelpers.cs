namespace SignalStore.Engine.Tools.Helpers;

public static class AsyncEnumerableFirstItemHelpers
{
    extension<T>(IAsyncEnumerable<T> items)
    {
        public async ValueTask<IAsyncEnumerable<T>> WaitForTheFirstItem(CancellationToken cancellationToken)
        {
            var started = items.GetAsyncEnumerator(cancellationToken);
            try
            {
                return ItemsOf(started, hasAnItem: await started.MoveNextAsync());
            }
            catch
            {
                await started.DisposeAsync();
                throw;
            }
        }
    }

    static async IAsyncEnumerable<T> ItemsOf<T>(IAsyncEnumerator<T> started, bool hasAnItem)
    {
        await using (started)
        {
            while (hasAnItem)
            {
                yield return started.Current;
                hasAnItem = await started.MoveNextAsync();
            }
        }
    }
}
