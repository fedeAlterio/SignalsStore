using Orleans.Concurrency;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Contracts.Spaces;

public interface ISpaceGrain : ISpacePartition, IGrainWithGuidKey
{
    ValueTask RemoveEverything();

    ValueTask SetValuesPersistence(ValuesPersistencePolicy policy);

    ValueTask<SetFunctionResult> SetFunction(SpaceFunctionDefinition function);

    ValueTask<RemoveFunctionResult> RemoveFunction(FunctionName name);

    ValueTask<IReadOnlyList<SpaceFunctionDefinition>> GetFunctions();

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<SpaceFunctionsAtAVersion> GetTheFunctionsAtTheirVersion();

    ValueTask SetAction(ActionDefinition action);

    ValueTask RemoveAction(ActionName name);

    ValueTask<IReadOnlyList<ActionDefinition>> GetActions();

    ValueTask<IReadOnlyList<ActionOutcome>> InvokeActions(IReadOnlyList<ActionInvocation> invocations);
}
