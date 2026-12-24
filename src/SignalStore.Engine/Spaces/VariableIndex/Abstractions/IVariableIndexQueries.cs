using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine.Spaces.VariableIndex.Abstractions;

public interface IVariableIndexQueries
{
    ValueTask<VariablePathsPage> FindThePage(Guid spaceId, VariablesPageRequest request, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<string>> FindTheTags(Guid spaceId, SearchedText text, int take, CancellationToken cancellationToken);
}
