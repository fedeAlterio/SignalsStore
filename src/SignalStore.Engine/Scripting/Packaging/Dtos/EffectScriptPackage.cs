namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public sealed record EffectScriptPackage(Guid Id, string Fingerprint, byte[] Image, PackagedEffectScript Script);

public sealed record PackagedEffectScript(string RequestKey, bool IsAsync, string[] CheckedPaths);
