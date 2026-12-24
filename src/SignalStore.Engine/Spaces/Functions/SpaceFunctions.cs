using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Functions.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ValuesPersistence;

namespace SignalStore.Engine.Spaces.Functions;

public sealed class SpaceFunctions(
    IPersistentState<SpaceGrainState> savedSpace,
    SpaceSignalModel space,
    SavedSpaceWriter savedSpaceWriter,
    FunctionCatalogScriptPackages catalogPackages,
    SpaceFunctionCatalogInUse catalogInUse,
    ILogger logger)
{
    public IReadOnlyList<SpaceFunctionDefinition> FunctionsInNameOrder =>
        [.. FunctionsByName.Values.OrderBy(static function => function.Name.Text, StringComparer.Ordinal)];

    public async ValueTask PrepareTheSavedFunctionsFromTheirPackageOrCompileThem(Guid spaceId, CancellationToken cancellationToken)
    {
        try
        {
            catalogInUse.Replace(await catalogPackages.PrepareTheCatalogSharedByTheSpace(spaceId, FunctionsByName.FunctionsTheCatalogCompiles(), cancellationToken));
        }
        catch (SignalStoreValidationException rejection)
        {
            logger.LogWarning(rejection, "The saved functions of the space no longer compile: scripts that call them fail until the functions are set again.");
        }
    }

    public ValueTask DeleteTheCatalogPackagesOfOtherFunctions(Guid spaceId, CancellationToken cancellationToken) =>
        catalogPackages.DeleteThePackagesOfOtherFunctions(spaceId, FunctionsByName.FunctionsTheCatalogCompiles(), cancellationToken);

    public ValueTask<SpaceFunctionCatalogChange> CompileTheChangeThatSets(SpaceFunctionDefinition function, Guid spaceId)
    {
        var functionsAfterTheChange = FunctionsByName.WithTheFunction(function);
        functionsAfterTheChange.RejectMoreFunctionsThanTheLimit();
        functionsAfterTheChange.RejectANameThatDiffersFromAnotherOnlyByCase(function.Name);
        space.RejectANameThatIsARootOfTheTree(function.Name);
        return CompileTheChange(functionsAfterTheChange, spaceId);
    }

    public ValueTask<SpaceFunctionCatalogChange> CompileTheChangeThatRemoves(FunctionName name, Guid spaceId)
    {
        RejectAFunctionThatDoesNotExist(name);
        return CompileTheChange(FunctionsByName.Remove(name), spaceId);
    }

    public ValueTask<SpaceFunctionCatalogChange> CompileTheChangeThatReplacesEveryFunction(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, Guid spaceId) =>
        CompileTheChange(functionsByName, spaceId);

    public ValueTask SaveTheChange(SpaceFunctionCatalogChange change, FunctionCatalogVersion version) =>
        SaveTheFunctions(new SpaceFunctionsAtAVersion(version, change.FunctionsByName));

    public ValueTask SaveTheFunctions(SpaceFunctionsAtAVersion functions) =>
        savedSpaceWriter.ReplaceAPartOfTheSavedSpaceAndSaveIt(static state => state.Functions, static (state, part) => state with { Functions = part }, functions);

    public SpaceFunctionsAtAVersion FunctionsAtTheirVersion => savedSpace.State.Functions;

    public FunctionCatalogVersion Version => savedSpace.State.Functions.Version;

    public void UseTheCatalogOf(SpaceFunctionCatalogChange change) => catalogInUse.Replace(change.Catalog);

    public void RejectPathsWhoseRootIsTheNameOfAFunction(IEnumerable<VariablePath> paths) =>
        FunctionsByName.RejectPathsWhoseRootIsTheNameOfAFunction(paths);

    public void RejectElementsBoundToABodyTheyDoNotMatch(IEnumerable<NewVariable> variables) =>
        FunctionsByName.RejectElementsBoundToABodyTheyDoNotMatch(variables);

    ImmutableDictionary<FunctionName, SpaceFunctionDefinition> FunctionsByName => savedSpace.State.Functions.FunctionsByName;

    void RejectAFunctionThatDoesNotExist(FunctionName name)
    {
        if (!FunctionsByName.ContainsKey(name))
        {
            throw new SignalStoreValidationException($"No function is named '{name}'.");
        }
    }

    async ValueTask<SpaceFunctionCatalogChange> CompileTheChange(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, Guid spaceId) =>
        new(functionsByName, await catalogPackages.PrepareTheCatalogSharedByTheSpace(spaceId, functionsByName.FunctionsTheCatalogCompiles(), CancellationToken.None));
}
