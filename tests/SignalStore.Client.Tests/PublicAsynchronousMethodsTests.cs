using System.Reflection;

namespace SignalStore.Client.Tests;

public sealed class PublicAsynchronousMethodsTests
{
    static readonly Type[] AsynchronousResults = [typeof(Task), typeof(Task<>), typeof(ValueTask), typeof(ValueTask<>), typeof(IAsyncEnumerable<>)];

    static readonly IReadOnlyList<MethodInfo> AsynchronousMethods =
    [
        .. typeof(SignalStoreClient).Assembly.GetExportedTypes()
            .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(static method => AsynchronousResults.Contains(WithoutTypeArguments(method.ReturnType)))
    ];

    [Fact]
    public void Every_asynchronous_method_ends_in_Async()
    {
        Assert.NotEmpty(AsynchronousMethods);
        Assert.Empty(AsynchronousMethods.Where(static method => !method.Name.EndsWith("Async", StringComparison.Ordinal)).Select(Describe));
    }

    [Fact]
    public void Every_asynchronous_method_ends_with_an_optional_cancellation_token() =>
        Assert.Empty(AsynchronousMethods
            .Where(static method => method.Name != nameof(IAsyncDisposable.DisposeAsync))
            .Where(static method => method.GetParameters() is not [.., { IsOptional: true } last] || last.ParameterType != typeof(CancellationToken))
            .Select(Describe));

    static Type WithoutTypeArguments(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

    static string Describe(MethodInfo method) => $"{method.DeclaringType!.Name}.{method.Name}";
}
