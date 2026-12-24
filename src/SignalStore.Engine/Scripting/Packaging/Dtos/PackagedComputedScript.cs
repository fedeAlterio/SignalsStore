namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public sealed record PackagedComputedScript(string RequestKey, string DeclarationName, int[] InputIndexesBySchemaSlot, PackagedComputedScriptFacts Facts);

public sealed record PackagedComputedScriptFacts(bool UsesTime, bool ReadsPreviousValueClockOrRandomness, string[] TemporalSlotKeys, string[] ReadVariablePaths, string[] CalledFunctions);
