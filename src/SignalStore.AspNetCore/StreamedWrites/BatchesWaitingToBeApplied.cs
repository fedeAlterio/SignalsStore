using SignalStore.AspNetCore.StreamedWrites.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.StreamedWrites;

public sealed class BatchesWaitingToBeApplied(VariablesNamedByNumber variables, int maximumWritesInOneEngineCall)
{
    readonly List<NumberedWrite> _writes = [];
    readonly Queue<WaitingBatch> _batchesWithoutAnOutcome = [];
    readonly HashSet<uint> _variablesInTheEngineCall = [];
    int _appliedWrites;

    public bool AreEnoughForAnEngineCall => _writes.Count >= maximumWritesInOneEngineCall;

    public bool HaveWritesToApply => _appliedWrites < _writes.Count;

    public void Add(WriteBatch batch)
    {
        foreach (var write in batch.Writes)
        {
            _writes.Add(new NumberedWrite(write.VariableNumber, write.ToWriteOf(variables.PathOf(write.VariableNumber))));
        }

        _batchesWithoutAnOutcome.Enqueue(new WaitingBatch(new BatchOutcome { BatchNumber = batch.BatchNumber }, _writes.Count - batch.Writes.Count, _writes.Count));
    }

    public IReadOnlyList<JsonValueWrite> PeekTheNextWritesWithoutARepeatedVariable()
    {
        _variablesInTheEngineCall.Clear();
        var nextWrites = new List<JsonValueWrite>(Math.Min(_writes.Count - _appliedWrites, maximumWritesInOneEngineCall));
        for (var index = _appliedWrites; index < _writes.Count && nextWrites.Count < maximumWritesInOneEngineCall && _variablesInTheEngineCall.Add(_writes[index].VariableNumber); index++)
        {
            nextWrites.Add(_writes[index].Write);
        }

        return nextWrites;
    }

    public WriteReply NoteTheOutcomesAndTakeTheFinishedBatches(IReadOnlyList<WriteOutcome> outcomesOfTheNextWrites)
    {
        var reply = new WriteReply();
        MoveTheFinishedBatchesTo(reply);
        foreach (var outcome in outcomesOfTheNextWrites)
        {
            var batch = _batchesWithoutAnOutcome.Peek();
            batch.Outcome.ListWhatWasNotWritten((uint)(_appliedWrites - batch.FirstWrite), _writes[_appliedWrites].Write, outcome);
            _appliedWrites++;
            MoveTheFinishedBatchesTo(reply);
        }

        ForgetTheWritesOnceAllAreApplied();
        return reply;
    }

    void MoveTheFinishedBatchesTo(WriteReply reply)
    {
        while (_batchesWithoutAnOutcome.TryPeek(out var batch) && batch.EndOfTheWrites <= _appliedWrites)
        {
            reply.BatchOutcomes.Add(_batchesWithoutAnOutcome.Dequeue().Outcome);
        }
    }

    void ForgetTheWritesOnceAllAreApplied()
    {
        if (!HaveWritesToApply)
        {
            _writes.Clear();
            _appliedWrites = 0;
        }
    }

    readonly record struct NumberedWrite(uint VariableNumber, JsonValueWrite Write);

    readonly record struct WaitingBatch(BatchOutcome Outcome, int FirstWrite, int EndOfTheWrites);
}
