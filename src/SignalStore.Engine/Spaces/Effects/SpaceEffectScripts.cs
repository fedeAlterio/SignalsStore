using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ScriptChanges;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class SpaceEffectScripts(SpaceSignalModel space, EffectScriptPackages packages, SpaceFunctionCatalogInUse functions)
{
    public async ValueTask PrepareEveryEffectFromItsPackagesOrCompileIt(Guid spaceId, CancellationToken cancellationToken)
    {
        var effectsWithTheirRequests = EveryInlineEffectWithItsPathAndCompilationRequest(functions.Catalog.Signatures);
        var preparations = await packages.PrepareTheScriptsOfTheActivation(spaceId, [.. effectsWithTheirRequests.Select(static entry => entry.Request)], cancellationToken);
        for (var index = 0; index < effectsWithTheirRequests.Count; index++)
        {
            effectsWithTheirRequests[index].Script.AdoptThePreparedScript(effectsWithTheirRequests[index].Request, preparations[index]);
        }
    }

    public async ValueTask<ScriptsPreparedAgainstAChange<EffectScriptCompilation>> PrepareEveryEffectAgainst(SpaceFunctionSignatures signatures, Guid spaceId, CancellationToken cancellationToken)
    {
        var signaturesBeforeTheChange = functions.Catalog.Signatures;
        var effectsWithTheirRequests = EveryInlineEffectWithItsPathAndCompilationRequest(signatures);
        var preparations = await packages.PrepareTheScriptsOfAChange(spaceId, [.. effectsWithTheirRequests.Select(static entry => entry.Request)], cancellationToken);
        return new ScriptsPreparedAgainstAChange<EffectScriptCompilation>(
            [.. effectsWithTheirRequests.Select((entry, index) => new ScriptPreparedAgainstAChange<EffectScriptCompilation>(
                entry.Path.ToString(),
                preparations[index],
                () => packages.CompilesWithoutError(entry.Request with { FunctionSignatures = signaturesBeforeTheChange }),
                preparation => entry.Script.AdoptThePreparedScript(entry.Request, preparation)))]);
    }

    public async ValueTask PackageTheEffectsNoPackageCoversYet(Guid spaceId, CancellationToken cancellationToken)
    {
        var preparations = await packages.PrepareTheScriptsOfAChange(spaceId, [.. EveryInlineEffectWithItsPathAndCompilationRequest(functions.Catalog.Signatures).Select(static entry => entry.Request)], cancellationToken);
        ScriptPreparationHelpers.ReleaseTheLeasesOf(preparations);
    }

    List<(VariablePath Path, EffectScriptForItsInputTypes Script, EffectScriptCompilationRequest Request)> EveryInlineEffectWithItsPathAndCompilationRequest(SpaceFunctionSignatures signatures)
    {
        using (Signal.UntrackedScope())
        {
            return [.. space.VariablesByPath
                .Where(static entry => entry.Value.Kind.Value is EffectSpaceVariable { Script.Value: EffectScriptForItsInputTypes })
                .Select(entry => (Path: entry.Key, Effect: (EffectSpaceVariable)entry.Value.Kind.Value!))
                .Select(entry => (entry.Path, Script: (EffectScriptForItsInputTypes)entry.Effect.Script.Value!, entry.Effect.InputPaths))
                .Select(entry => (entry.Path, entry.Script, Request: entry.Script.CompilationRequestFor(space.ScriptValueTypesOf(entry.InputPaths), signatures)))];
        }
    }
}
