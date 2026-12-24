namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public sealed record ComputedScriptPackage(Guid Id, string Fingerprint, byte[] Image, IReadOnlyList<PackagedComputedScript> Scripts);
