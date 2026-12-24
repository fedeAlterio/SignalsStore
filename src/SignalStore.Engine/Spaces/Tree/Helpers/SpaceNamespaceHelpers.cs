using SignalStore.Contracts.Namespaces;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Tree.Helpers;

public static class SpaceNamespaceHelpers
{
    public static void CreateTheMissingAncestorsOf(this SpaceSignalModel space, VariablePath path, Provenance provenance)
    {
        foreach (var ancestor in path.Ancestors)
        {
            if (!space.IsANamespace(ancestor))
            {
                space.AddOrReplaceNamespace(NamespaceDefinition.Create(ancestor, "", provenance));
            }
        }
    }

    public static void RejectNamespacePathsThatCollideWithVariables(this SpaceSignalModel space, IEnumerable<VariablePath> namespacePaths)
    {
        foreach (var path in namespacePaths)
        {
            if (space.HasVariable(path))
            {
                throw new SignalStoreValidationException($"'{path}' cannot be a namespace: it is a variable.");
            }

            if (path.Ancestors.FirstOrDefault(space.HasVariable) is { Text: not null } variableAncestor)
            {
                throw new SignalStoreValidationException($"'{path}' cannot be created: '{variableAncestor}' is a variable, not a namespace.");
            }
        }
    }

    public static void RejectPathsThatAreNotNamespaces(this SpaceSignalModel space, IEnumerable<VariablePath> paths)
    {
        if (paths.FirstOrDefault(path => !space.IsANamespace(path)) is { Text: not null } unknown)
        {
            throw new SignalStoreValidationException($"'{unknown}' is not a namespace.");
        }
    }

    public static List<VariablePath> VariablesAtOrBelowAnyOf(this SpaceSignalModel space, IReadOnlyList<VariablePath> namespacePaths) =>
        [.. space.VariablesByPath.Keys.Where(path => namespacePaths.Any(namespacePath => path.IsAtOrBelow(namespacePath)))];

    public static List<VariablePath> NamespacesAtOrBelowAnyOf(this SpaceSignalModel space, IReadOnlyList<VariablePath> namespacePaths) =>
        [.. space.NamespacesByPath.Keys.Where(path => namespacePaths.Any(namespacePath => path.IsAtOrBelow(namespacePath)))];

    public static IReadOnlyList<SpaceTreeChild> ChildrenOf(this SpaceSignalModel space, TreeParent parent, Func<VariablePath, GrainOfANamespace> grainOf) =>
        space.ChildrenOf(parent, definition => new SpaceTreeChild(new NamespaceInTheTree(definition, grainOf(definition.Path))), static variable => new SpaceTreeChild(variable.ToSnapshot()));

    public static IReadOnlyList<StreamedTreeChild> ChildrenWithoutTheirValuesOf(this SpaceSignalModel space, TreeParent parent, Func<VariablePath, GrainOfANamespace> grainOf) =>
        space.ChildrenOf(parent, definition => new StreamedTreeChild(new NamespaceInTheTree(definition, grainOf(definition.Path))), static variable => new StreamedTreeChild(new StreamedTreeVariable(variable.Path, variable.Kind.Name, variable.ValueType)));

    public static int NewElementsOfANewNamespaceAt(this SpaceSignalModel space, VariablePath path) =>
        space.MissingNamespacesAmongTheAncestorsOf(path) + 1;

    public static int NewElementsOfAVariableAt(this SpaceSignalModel space, VariablePath path) =>
        space.MissingNamespacesAmongTheAncestorsOf(path) + (space.HasVariable(path) ? 0 : 1);

    public static int MissingNamespacesAmongTheAncestorsOf(this SpaceSignalModel space, VariablePath path) =>
        path.Ancestors.Count(ancestor => !space.IsANamespace(ancestor));

    static IReadOnlyList<TChild> ChildrenOf<TChild>(this SpaceSignalModel space, TreeParent parent, Func<NamespaceDefinition, TChild> describeANamespace, Func<SpaceVariableSignalModel, TChild> describeAVariable)
    {
        var parentPath = parent.Value is TheNamespaceAt namespaceAt ? namespaceAt.Path : (VariablePath?)null;
        if (parentPath is { } path)
        {
            space.RejectPathsThatAreNotNamespaces([path]);
        }

        var namespaces = space.NamespacesByPath.Values.Where(definition => definition.Path.IsADirectChildOf(parentPath)).Select(definition => (definition.Path, Child: describeANamespace(definition)));
        var variables = space.VariablesByPath.Values.Where(variable => variable.Path.IsADirectChildOf(parentPath)).Select(variable => (variable.Path, Child: describeAVariable(variable)));
        return [.. namespaces.Concat(variables).OrderBy(static child => child.Path.Text, StringComparer.Ordinal).Select(static child => child.Child)];
    }

    static bool IsADirectChildOf(this VariablePath path, VariablePath? parentPath) =>
        parentPath is { } parent ? path.HasParent && path.Parent == parent : !path.HasParent;
}
