using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class ComputedScriptCompilerTests
{
    readonly ComputedScriptCompiler _compiler = new();

    [Fact]
    public void Two_requests_with_the_same_source_and_input_types_share_one_compilation()
    {
        using var first = _compiler.Compile(Request("return home.a + 1;"));
        using var second = _compiler.Compile(Request("return home.a + 1;"));

        Assert.Same(first.Value, second.Value);
    }

    [Fact]
    public void The_same_source_with_other_input_types_is_compiled_again()
    {
        using var asFloat = _compiler.Compile(Request("return home.a + 1;"));
        using var asInteger = _compiler.Compile(Request("return home.a + 1;", typeof(int)));

        Assert.NotSame(asFloat.Value, asInteger.Value);
    }

    static ComputedScriptCompilationRequest Request(string source, Type? inputType = null) =>
        new(source, [VariablePath.ParseOrThrow("home.a")], [inputType ?? typeof(double)], typeof(double), SpaceFunctionSignatures.None);

}
