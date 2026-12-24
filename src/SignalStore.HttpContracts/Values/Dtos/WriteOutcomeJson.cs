using System.Text.Json.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Values.Dtos;

public sealed record WriteOutcomesJson(IReadOnlyList<WriteOutcomeJson> Outcomes);

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(WrittenJson), "written")]
[JsonDerivedType(typeof(IgnoredAsOlderJson), "ignoredAsOlder")]
[JsonDerivedType(typeof(RejectedWriteJson), "rejected")]
public abstract record WriteOutcomeJson(VariablePath Path);

public sealed record WrittenJson(VariablePath Path) : WriteOutcomeJson(Path);

public sealed record IgnoredAsOlderJson(VariablePath Path) : WriteOutcomeJson(Path);

public sealed record RejectedWriteJson(VariablePath Path, string Reason) : WriteOutcomeJson(Path);
