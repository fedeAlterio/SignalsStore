using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Tree.Helpers;

public static class TreeParentHelpers
{
    extension(VariablePath path)
    {
        public TreeParent TreeParent => path.HasParent ? new TheNamespaceAt(path.Parent) : TheSpaceRoot.Instance;
    }

    public static TreeParent ToTreeParent(this VariablePath? namespacePath) => namespacePath is { } path ? new TheNamespaceAt(path) : TheSpaceRoot.Instance;

    public static string DescribeWhereTheChildrenAre(this TreeParent parent) => parent.Value switch
    {
        TheNamespaceAt namespaceAt => $"The content of '{namespaceAt.Path}'",
        TheSpaceRoot => "The root of the space",
        _ => throw new ArgumentOutOfRangeException(nameof(parent))
    };
}
