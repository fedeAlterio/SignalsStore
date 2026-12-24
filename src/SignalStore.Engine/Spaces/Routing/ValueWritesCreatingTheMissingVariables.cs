using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.Routing.Dtos;

namespace SignalStore.Engine.Spaces.Routing;

public sealed class ValueWritesCreatingTheMissingVariables(ISignalStoreSpaces spaces)
{
    public async ValueTask<IReadOnlyList<WriteOutcome>> Write(Guid spaceId, IReadOnlyList<ValueWriteToAMaybeMissingVariable> writes)
    {
        WriteOutcome[] outcomes = [.. (await spaces.WriteJsonValues(spaceId, [.. writes.Select(static write => write.Write)])).OutcomesInWriteOrder];
        var waitingWrites = RejectTheValuesThatDoNotFitTheirNewVariable(WritesWaitingForTheirVariable(writes, outcomes), outcomes);
        if (waitingWrites.Count == 0)
        {
            return outcomes;
        }

        var creationFailures = await CreateTheVariablesOf(waitingWrites, spaceId);
        await RepeatTheWritesWhoseVariableNowExists(spaceId, waitingWrites, creationFailures, outcomes);
        return outcomes;
    }

    static List<WriteWaitingForItsVariable> WritesWaitingForTheirVariable(IReadOnlyList<ValueWriteToAMaybeMissingVariable> writes, IReadOnlyList<WriteOutcome> outcomes)
    {
        var waitingWrites = new List<WriteWaitingForItsVariable>();
        for (var index = 0; index < writes.Count; index++)
        {
            if (outcomes[index].Value is RejectedAsTheVariableIsMissing && writes[index].WhenTheVariableIsMissing.Value is CreateAPlainVariable creation)
            {
                waitingWrites.Add(new WriteWaitingForItsVariable(index, writes[index].Write, creation.Type));
            }
        }

        return waitingWrites;
    }

    static List<WriteWaitingForItsVariable> RejectTheValuesThatDoNotFitTheirNewVariable(IReadOnlyList<WriteWaitingForItsVariable> waitingWrites, WriteOutcome[] outcomes)
    {
        var fittingWrites = new List<WriteWaitingForItsVariable>();
        foreach (var waiting in waitingWrites)
        {
            if (waiting.ReasonWhyTheValueDoesNotFit() is { } reason)
            {
                outcomes[waiting.Index] = new RejectedWrite(reason);
            }
            else
            {
                fittingWrites.Add(waiting);
            }
        }

        return fittingWrites;
    }

    async ValueTask<IReadOnlyDictionary<VariablePath, string>> CreateTheVariablesOf(IReadOnlyList<WriteWaitingForItsVariable> waitingWrites, Guid spaceId)
    {
        List<NewVariable> variables = [.. waitingWrites.DistinctBy(static waiting => waiting.Write.Path).Select(static waiting => waiting.ToNewVariable())];
        try
        {
            await spaces.AddVariables(spaceId, variables, VariableConflictPolicy.Skip);
            return new Dictionary<VariablePath, string>();
        }
        catch (SignalStoreValidationException)
        {
            return await CreateTheVariablesOneByOne(variables, spaceId);
        }
    }

    async ValueTask<IReadOnlyDictionary<VariablePath, string>> CreateTheVariablesOneByOne(IReadOnlyList<NewVariable> variables, Guid spaceId)
    {
        var failures = new Dictionary<VariablePath, string>();
        foreach (var variable in variables)
        {
            try
            {
                await spaces.AddVariables(spaceId, [variable], VariableConflictPolicy.Skip);
            }
            catch (SignalStoreValidationException rejection)
            {
                failures[variable.Path] = rejection.Message;
            }
        }

        return failures;
    }

    async ValueTask RepeatTheWritesWhoseVariableNowExists(Guid spaceId, IReadOnlyList<WriteWaitingForItsVariable> waitingWrites, IReadOnlyDictionary<VariablePath, string> creationFailures, WriteOutcome[] outcomes)
    {
        foreach (var failed in waitingWrites.Where(waiting => creationFailures.ContainsKey(waiting.Write.Path)))
        {
            outcomes[failed.Index] = new RejectedWrite(creationFailures[failed.Write.Path]);
        }

        List<WriteWaitingForItsVariable> repeatedWrites = [.. waitingWrites.Where(waiting => !creationFailures.ContainsKey(waiting.Write.Path))];
        var repeatedOutcomes = (await spaces.WriteJsonValues(spaceId, [.. repeatedWrites.Select(static waiting => waiting.Write)])).OutcomesInWriteOrder;
        foreach (var (repeated, outcome) in repeatedWrites.Zip(repeatedOutcomes))
        {
            outcomes[repeated.Index] = outcome;
        }
    }

    readonly record struct WriteWaitingForItsVariable(int Index, JsonValueWrite Write, VariableValueType Type)
    {
        public string? ReasonWhyTheValueDoesNotFit() => Type.ReadFromReceivedValue(Write.Value).Value switch
        {
            RejectedVariableValue unreadable => unreadable.Reason,
            ValueReadFromJson read => (read.Value.AcceptAs(Type).Value as RejectedVariableValue)?.Reason,
            _ => throw new InvalidOperationException("Reading a value answers either the value or why it is rejected.")
        };

        public NewVariable ToNewVariable() =>
            new(Write.Path, PlainVariableDefinition.StartingAt(VariableShapeHelpers.CreateShape(Type, UnspecifiedSemantics.Instance), Type.DefaultValue), "", []);
    }
}
