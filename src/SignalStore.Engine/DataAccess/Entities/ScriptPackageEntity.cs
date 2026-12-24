namespace SignalStore.Engine.DataAccess.Entities;

public sealed class ScriptPackageEntity
{
    public const int MaximumFingerprintLength = 200;
    public const int MaximumScriptKindLength = 20;

    public required Guid Id { get; init; }

    public required Guid SpaceId { get; init; }

    public required string ScriptKind { get; init; }

    public required string Fingerprint { get; init; }

    public required byte[] Image { get; init; }

    public required string PackagedScriptsJson { get; init; }
}
