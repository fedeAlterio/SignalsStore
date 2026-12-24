using R3Async;
using R3Async.Subjects;

namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public sealed class VariableIndexChanges
{
    readonly ISubject<ChangedVariableIndex> _changes = Subject.Create<ChangedVariableIndex>();

    public ValueTask TellThatTheIndexChanged(ChangedVariableIndex changed, CancellationToken cancellationToken) => _changes.OnNextAsync(changed, cancellationToken);

    public AsyncObservable<ChangedVariableIndex> ChangesOf(Guid spaceId) =>
        _changes.Values.Where(changed => changed.Value is not TheIndexOfASpace ofASpace || ofASpace.SpaceId == spaceId);
}

public union ChangedVariableIndex(TheIndexOfASpace, TheIndexOfAnySpace);

public sealed record TheIndexOfASpace(Guid SpaceId);

public sealed record TheIndexOfAnySpace
{
    public static TheIndexOfAnySpace Instance { get; } = new();
}
