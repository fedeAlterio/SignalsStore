using System.Text.Json.Serialization;

namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public sealed record FunctionCatalogScriptPackage(Guid Id, string Fingerprint, byte[] Image, PackagedFunctionCatalog Catalog);

public sealed record PackagedFunctionCatalog(PackagedSpaceFunction[] Functions);

[JsonPolymorphic]
[JsonDerivedType(typeof(PackagedFunctionWithComputedFacts), "computedFacts")]
[JsonDerivedType(typeof(PackagedEffectBodyFunction), "effectBody")]
public abstract record PackagedSpaceFunction(string Name, PackagedComputedScriptFacts DirectFacts);

public sealed record PackagedFunctionWithComputedFacts(string Name, PackagedComputedScriptFacts DirectFacts) : PackagedSpaceFunction(Name, DirectFacts);

public sealed record PackagedEffectBodyFunction(string Name, PackagedComputedScriptFacts DirectFacts, bool Awaits, string[] CheckedPaths) : PackagedSpaceFunction(Name, DirectFacts);
