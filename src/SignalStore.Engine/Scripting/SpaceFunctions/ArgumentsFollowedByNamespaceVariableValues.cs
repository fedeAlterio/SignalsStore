using System.Collections;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed class ArgumentsFollowedByNamespaceVariableValues(object?[] arguments, IReadOnlyList<object?> namespaceVariableValues) : IReadOnlyList<object?>
{
    public int Count => arguments.Length + namespaceVariableValues.Count;

    public object? this[int index] => index < arguments.Length ? arguments[index] : namespaceVariableValues[index - arguments.Length];

    public IEnumerator<object?> GetEnumerator() => arguments.Concat(namespaceVariableValues).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
