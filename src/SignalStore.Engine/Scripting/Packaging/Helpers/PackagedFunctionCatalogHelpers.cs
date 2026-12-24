using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class PackagedFunctionCatalogHelpers
{
    public static string RequestKey(this ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder) =>
        ScriptPackageKeyHelpers.RequestKeyOf([.. functionsInNameOrder.Select(RequestKeyPartOf)]);

    public static Guid IdOfTheCatalogPackageOf(this ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder, Guid spaceId) =>
        ScriptPackageKeyHelpers.PackageIdOf(spaceId.ToString(), ScriptPackageFingerprintHelpers.FingerprintOfThisBuild, functionsInNameOrder.RequestKey());

    static string RequestKeyPartOf(SpaceFunctionDefinition function) => function.Value switch
    {
        ScalarFunctionDefinition scalar =>
            $"scalar {scalar.Name}({PartOf(scalar.Parameters)}) -> {scalar.ReturnType.ScriptValueType().FullName}: {scalar.Body}",
        ComputedBodyFunctionDefinition computedBody =>
            $"computed body {computedBody.Name}({PartOf(computedBody.Parameters)}) [{PartOf(computedBody.NamespaceVariables)}] -> {computedBody.ResultType.ScriptValueType().FullName}: {computedBody.Body}",
        EffectBodyFunctionDefinition effectBody =>
            $"effect body {effectBody.Name}({PartOf(effectBody.Parameters)}) [{PartOf(effectBody.NamespaceVariables)}]: {effectBody.Body}",
        _ => throw new ArgumentOutOfRangeException(nameof(function), function.Value, "A space function must hold one of its cases.")
    };

    static string PartOf(FunctionParameters parameters) =>
        parameters.InDeclarationOrder.Select(static parameter => $"{parameter.Name}:{parameter.Type.ScriptValueType().FullName}").Joined();

    static string PartOf(IEnumerable<FunctionNamespaceVariable> namespaceVariables) =>
        namespaceVariables.Select(static variable => $"{variable.RelativePath}:{variable.Type.ScriptValueType().FullName}").Joined();

    static string PartOf(IEnumerable<EffectFunctionNamespaceVariable> namespaceVariables) =>
        namespaceVariables.Select(static variable => $"{variable.RelativePath}:{variable.Type.ScriptValueType().FullName}:{variable.Role}").Joined();
}
