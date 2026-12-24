using SignalStore.Client.Values.Writing.Helpers;
using SignalStore.Contracts.Paths;
using SignalStore.GrpcContracts.V1;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Values.Writing;

sealed class WriteInProgress
{
    readonly TaskCompletionSource<IReadOnlyList<WriteOutcomeJson>> _outcomes = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly CancellationToken _cancellationToken;

    public WriteInProgress(IReadOnlyList<ValueWriteJson> values, CancellationToken cancellationToken)
    {
        ValueWriteJson[] valuesAtThisMoment = [.. values];
        Paths = [.. valuesAtThisMoment.Select(static value => value.Path)];
        MessagesWithoutTheirVariable = [.. valuesAtThisMoment.Select(static value => value.ToMessageWithoutItsVariable())];
        SizeInBytes = MessagesWithoutTheirVariable.Sum(static message => message.SizeInBytesOnceSent());
        _cancellationToken = cancellationToken;
    }

    public IReadOnlyList<VariablePath> Paths { get; }

    public IReadOnlyList<ValueWrite> MessagesWithoutTheirVariable { get; }

    public int SizeInBytes { get; }

    public bool IsNoLongerWanted => _cancellationToken.IsCancellationRequested;

    public Task<IReadOnlyList<WriteOutcomeJson>> WaitForTheOutcomes() => _outcomes.Task.WaitAsync(_cancellationToken);

    public void FinishWith(IReadOnlyList<WriteOutcomeJson> outcomes) => _outcomes.TrySetResult(outcomes);

    public void FailWith(Exception failure)
    {
        _outcomes.TrySetException(failure);
        MarkTheFailureAsObservedEvenIfNobodyWaitsForIt();
    }

    void MarkTheFailureAsObservedEvenIfNobodyWaitsForIt() => _ = _outcomes.Task.Exception;
}
