namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public sealed record ActionScriptPackage(Guid Id, string Fingerprint, byte[] Image, PackagedActionScript Script);

public sealed record PackagedActionScript(string RequestKey);
