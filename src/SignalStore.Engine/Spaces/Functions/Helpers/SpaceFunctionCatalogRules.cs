using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Functions.Helpers;

public static class SpaceFunctionCatalogRules
{
    extension(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName)
    {
        public void RejectMoreFunctionsThanTheLimit()
        {
            if (functionsByName.Count > SpaceFunctionLimits.MaximumFunctionsPerSpace)
            {
                throw new SignalStoreValidationException($"A space holds at most {SpaceFunctionLimits.MaximumFunctionsPerSpace} functions.");
            }
        }

        public void RejectANameThatDiffersFromAnotherOnlyByCase(FunctionName name)
        {
            if (functionsByName.Keys.FirstOrDefault(other => other != name && string.Equals(other.Text, name.Text, StringComparison.OrdinalIgnoreCase)) is { Text: not null } other)
            {
                throw new SignalStoreValidationException($"The function '{name}' differs from '{other}' only by case.");
            }
        }

        public void RejectPathsWhoseRootIsTheNameOfAFunction(IEnumerable<VariablePath> paths)
        {
            foreach (var path in paths)
            {
                var root = path.Segments[0];
                if (functionsByName.Keys.Any(name => name.Text == root))
                {
                    throw new SignalStoreValidationException($"'{path}' starts with '{root}', which is the name of a function.");
                }
            }
        }
    }

    public static void RejectANameThatIsARootOfTheTree(this SpaceSignalModel space, FunctionName name)
    {
        if (VariablePath.Parse(name.Text).Value is ParsedVariablePath parsed && (space.IsANamespace(parsed.Path) || space.HasVariable(parsed.Path)))
        {
            throw new SignalStoreValidationException($"The function '{name}' has the name of a root of the variable tree.");
        }
    }

    public static IReadOnlyList<SpaceFunctionDefinition> FunctionsTheCatalogCompiles(this ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName) =>
        [.. functionsByName.Values];

    public static ImmutableDictionary<FunctionName, SpaceFunctionDefinition> WithTheFunction(this ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, SpaceFunctionDefinition function) =>
        functionsByName.SetItem(function.Name, function);
}
