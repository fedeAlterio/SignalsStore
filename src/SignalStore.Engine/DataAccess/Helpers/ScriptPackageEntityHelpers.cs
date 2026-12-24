using System.Text.Json;
using SignalStore.Engine.DataAccess.Entities;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.DataAccess.Helpers;

public static class ScriptPackageEntityHelpers
{
    static readonly JsonSerializerOptions ReadingWhatThePostgresTypeReordered = new() { AllowOutOfOrderMetadataProperties = true };

    public static ScriptPackageEntity ToEntity(this SpaceScriptPackage package, Guid spaceId) => package.Value switch
    {
        ComputedScriptPackage computed => new ScriptPackageEntity
        {
            Id = computed.Id,
            SpaceId = spaceId,
            ScriptKind = nameof(ScriptPackageKind.Computed),
            Fingerprint = computed.Fingerprint,
            Image = computed.Image,
            PackagedScriptsJson = JsonSerializer.Serialize(computed.Scripts)
        },
        EffectScriptPackage effect => new ScriptPackageEntity
        {
            Id = effect.Id,
            SpaceId = spaceId,
            ScriptKind = nameof(ScriptPackageKind.Effect),
            Fingerprint = effect.Fingerprint,
            Image = effect.Image,
            PackagedScriptsJson = JsonSerializer.Serialize(effect.Script)
        },
        FunctionCatalogScriptPackage functionCatalog => new ScriptPackageEntity
        {
            Id = functionCatalog.Id,
            SpaceId = spaceId,
            ScriptKind = nameof(ScriptPackageKind.FunctionCatalog),
            Fingerprint = functionCatalog.Fingerprint,
            Image = functionCatalog.Image,
            PackagedScriptsJson = JsonSerializer.Serialize(functionCatalog.Catalog)
        },
        ActionScriptPackage action => new ScriptPackageEntity
        {
            Id = action.Id,
            SpaceId = spaceId,
            ScriptKind = nameof(ScriptPackageKind.Action),
            Fingerprint = action.Fingerprint,
            Image = action.Image,
            PackagedScriptsJson = JsonSerializer.Serialize(action.Script)
        },
        UnreadableScriptPackage => throw new InvalidOperationException("An unreadable script package is never saved."),
        _ => throw new ArgumentOutOfRangeException(nameof(package))
    };

    public static SpaceScriptPackage ToPackage(this ScriptPackageEntity entity)
    {
        if (!Enum.TryParse<ScriptPackageKind>(entity.ScriptKind, out var scriptKind))
        {
            return new UnreadableScriptPackage(entity.Id, $"Unknown script kind '{entity.ScriptKind}'.");
        }

        try
        {
            return entity.ToPackageOf(scriptKind);
        }
        catch (JsonException unreadableScripts)
        {
            return new UnreadableScriptPackage(entity.Id, unreadableScripts.Message);
        }
    }

    static SpaceScriptPackage ToPackageOf(this ScriptPackageEntity entity, ScriptPackageKind scriptKind) => scriptKind switch
    {
        ScriptPackageKind.Computed => new ComputedScriptPackage(entity.Id, entity.Fingerprint, entity.Image, JsonSerializer.Deserialize<PackagedComputedScript[]>(entity.PackagedScriptsJson, ReadingWhatThePostgresTypeReordered) ?? throw new JsonException("The computed scripts are null.")),
        ScriptPackageKind.Effect => new EffectScriptPackage(entity.Id, entity.Fingerprint, entity.Image, JsonSerializer.Deserialize<PackagedEffectScript>(entity.PackagedScriptsJson, ReadingWhatThePostgresTypeReordered) ?? throw new JsonException("The effect script is null.")),
        ScriptPackageKind.FunctionCatalog => new FunctionCatalogScriptPackage(entity.Id, entity.Fingerprint, entity.Image, JsonSerializer.Deserialize<PackagedFunctionCatalog>(entity.PackagedScriptsJson, ReadingWhatThePostgresTypeReordered) ?? throw new JsonException("The function catalog is null.")),
        ScriptPackageKind.Action => new ActionScriptPackage(entity.Id, entity.Fingerprint, entity.Image, JsonSerializer.Deserialize<PackagedActionScript>(entity.PackagedScriptsJson, ReadingWhatThePostgresTypeReordered) ?? throw new JsonException("The action script is null.")),
        _ => throw new ArgumentOutOfRangeException(nameof(scriptKind))
    };
}
