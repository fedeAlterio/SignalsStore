using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed class VariableSearch(IVariableIndexQueries index, ISignalStoreSpaces spaces)
{
    public async ValueTask<VariablesPage> FindThePage(Guid spaceId, VariablesPageRequest request, CancellationToken cancellationToken)
    {
        var page = await FindThePathsOfThePage(spaceId, request, cancellationToken);
        return new VariablesPage(page.Total, page.Paths.Count == 0 ? [] : await spaces.GetVariables(spaceId, page.Paths), page.Namespaces);
    }

    public async ValueTask<VariablePathsPage> FindThePathsOfThePage(Guid spaceId, VariablesPageRequest request, CancellationToken cancellationToken)
    {
        var page = await index.FindThePage(spaceId, request, cancellationToken);
        if (page.Total == 0)
        {
            await FailIfTheSpaceWasDeleted(spaceId);
        }

        return page;
    }

    public async ValueTask<IReadOnlyList<string>> FindTheTags(Guid spaceId, SearchedText text, int take, CancellationToken cancellationToken)
    {
        var tags = await index.FindTheTags(spaceId, text, take, cancellationToken);
        if (tags.Count == 0)
        {
            await FailIfTheSpaceWasDeleted(spaceId);
        }

        return tags;
    }

    async ValueTask FailIfTheSpaceWasDeleted(Guid spaceId) => await spaces.SpaceRoot(spaceId).GetChildPartitionRouting();
}
