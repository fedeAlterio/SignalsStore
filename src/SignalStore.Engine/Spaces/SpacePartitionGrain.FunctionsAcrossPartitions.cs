using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Disposal;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Functions.Helpers;
using SignalStore.Engine.Spaces.ScriptChanges;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public async ValueTask<SetFunctionResult> SetFunction(SpaceFunctionDefinition function)
    {
        var stoppedElements = await ApplyTheFunctionChangeHereAndInEveryChildPartition(function.Name, await _functions.CompileTheChangeThatSets(function, PartitionIdentity.SpaceId));
        return new SetFunctionResult(stoppedElements.WarnThatTheChangeStopsThem(function.Name));
    }

    public async ValueTask<RemoveFunctionResult> RemoveFunction(FunctionName name)
    {
        var stoppedElements = await ApplyTheFunctionChangeHereAndInEveryChildPartition(name, await _functions.CompileTheChangeThatRemoves(name, PartitionIdentity.SpaceId));
        return new RemoveFunctionResult(stoppedElements.WarnThatTheRemovalStopsThem(name));
    }

    public ValueTask<IReadOnlyList<SpaceFunctionDefinition>> GetFunctions() => ValueTask.FromResult(_functions.FunctionsInNameOrder);

    public ValueTask<SpaceFunctionsAtAVersion> GetTheFunctionsAtTheirVersion() => ValueTask.FromResult(_functions.FunctionsAtTheirVersion);

    protected virtual ValueTask AdoptTheLatestFunctionsOfTheSpace() => ValueTask.CompletedTask;

    protected async ValueTask<IReadOnlyList<VariablePath>> FindTheElementsAFunctionChangeStopsHereOrInAChildPartitionOrReject(
        FunctionName changedFunction,
        ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName)
    {
        var change = await _functions.CompileTheChangeThatReplacesEveryFunction(functionsByName, PartitionIdentity.SpaceId);
        using var catalogOfTheChange = change.Catalog;
        using var preparedScripts = await PrepareEveryScriptAgainst(change);
        preparedScripts.RejectAScriptTheChangeWouldStopCompiling();
        return
        [
            .. _space.PathsOfTheElementsTheChangeStops(changedFunction, functionsByName),
            .. await FindTheElementsAFunctionChangeStopsInTheChildPartitionsOrReject(changedFunction, functionsByName)
        ];
    }

    protected async ValueTask AdoptTheFunctionsIfTheyAreNewer(SpaceFunctionsAtAVersion functions)
    {
        if (!functions.Version.IsNewerThan(_functions.Version))
        {
            return;
        }

        var change = await _functions.CompileTheChangeThatReplacesEveryFunction(functions.FunctionsByName, PartitionIdentity.SpaceId);
        using var catalogUntilAdopted = new DisposedUnlessCompleted();
        catalogUntilAdopted.Track(change.Catalog);
        using var preparedScripts = await PrepareEveryScriptAgainst(change);
        await SaveAndUseTheFunctionChange(change, functions.Version, preparedScripts);
        catalogUntilAdopted.Complete();
    }

    ValueTask DeleteTheFunctionCatalogsTheSpaceNoLongerUsesIfThisIsTheRoot() =>
        PartitionIdentity.Value is TheRootPartition root
            ? _functions.DeleteTheCatalogPackagesOfOtherFunctions(root.SpaceId, CancellationToken.None)
            : ValueTask.CompletedTask;

    async ValueTask<IReadOnlyList<VariablePath>> ApplyTheFunctionChangeHereAndInEveryChildPartition(FunctionName changedFunction, SpaceFunctionCatalogChange change)
    {
        var stoppedElements = _space.PathsOfTheElementsTheChangeStops(changedFunction, change.FunctionsByName);
        using (var catalogUntilAdopted = new DisposedUnlessCompleted())
        {
            catalogUntilAdopted.Track(change.Catalog);
            using var preparedScripts = await PrepareEveryScriptAgainst(change);
            preparedScripts.RejectAScriptTheChangeWouldStopCompiling();
            stoppedElements = [.. stoppedElements, .. await FindTheElementsAFunctionChangeStopsInTheChildPartitionsOrReject(changedFunction, change.FunctionsByName)];
            await SaveAndUseTheFunctionChange(change, _functions.Version.Next(), preparedScripts);
            catalogUntilAdopted.Complete();
        }

        await TellTheChildPartitionsBehindTheFunctions();
        return stoppedElements;
    }

    async ValueTask SaveAndUseTheFunctionChange(SpaceFunctionCatalogChange change, FunctionCatalogVersion version, ScriptsOfAPartitionPreparedAgainstAFunctionChange preparedScripts)
    {
        await _functions.SaveTheChange(change, version);
        using (_effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges())
        {
            preparedScripts.AdoptEveryScript();
            _functions.UseTheCatalogOf(change);
        }
    }

    async ValueTask<ScriptsOfAPartitionPreparedAgainstAFunctionChange> PrepareEveryScriptAgainst(SpaceFunctionCatalogChange change)
    {
        var newSignatures = change.Catalog.Value.Signatures;
        if (newSignatures == _functionCatalog.Catalog.Signatures)
        {
            return ScriptsOfAPartitionPreparedAgainstAFunctionChange.NoScriptToPrepare();
        }

        using var preparedUntilReturned = new DisposedUnlessCompleted();
        var computed = preparedUntilReturned.Track(await _computedVariables.PrepareEveryComputedAgainst(newSignatures, change.Catalog.Value, ScriptPackageSpaceKey, CancellationToken.None));
        var effects = preparedUntilReturned.Track(await _effectScripts.PrepareEveryEffectAgainst(newSignatures, ScriptPackageSpaceKey, CancellationToken.None));
        var actions = preparedUntilReturned.Track(await _actions.PrepareEveryActionAgainst(newSignatures, ScriptPackageSpaceKey));
        preparedUntilReturned.Complete();
        return new ScriptsOfAPartitionPreparedAgainstAFunctionChange(computed, effects, actions);
    }

    async ValueTask<IEnumerable<VariablePath>> FindTheElementsAFunctionChangeStopsInTheChildPartitionsOrReject(
        FunctionName changedFunction,
        ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName)
    {
        var stoppedInEachChildPartition = await AskAFewTogether(ChildPartitions.ByNamespacePath.Keys, childPartition =>
            ChildPartitionAt(childPartition).FindTheElementsAFunctionChangeStopsOrReject(changedFunction, functionsByName));
        return stoppedInEachChildPartition.SelectMany(static stopped => stopped);
    }
}
