using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation;

public union ScriptPreparation<TCompilation>(PreparedScript<TCompilation>, ScriptThatDoesNotCompile) where TCompilation : class, IDisposable;

public sealed record PreparedScript<TCompilation>(Lease<TCompilation> Compilation) where TCompilation : class, IDisposable;

public sealed record ScriptThatDoesNotCompile(string Error);
