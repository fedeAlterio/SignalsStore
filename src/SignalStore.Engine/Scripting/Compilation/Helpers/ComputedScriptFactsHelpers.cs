using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Functions;

namespace SignalStore.Engine.Scripting.Compilation.Helpers;

public static class ComputedScriptFactsHelpers
{
    public const string PreviousValueParameterName = "previous";

    static readonly HashSet<(Type?, string)> ClockPropertiesByDeclaringType =
    [
        (typeof(SpaceScriptContext), nameof(SpaceScriptContext.Now)),
        (typeof(DateTime), nameof(DateTime.Now)),
        (typeof(DateTime), nameof(DateTime.UtcNow)),
        (typeof(DateTime), nameof(DateTime.Today)),
        (typeof(DateTimeOffset), nameof(DateTimeOffset.Now)),
        (typeof(DateTimeOffset), nameof(DateTimeOffset.UtcNow))
    ];

    static readonly HashSet<(Type?, string)> MethodsDrawingRandomness =
    [
        (typeof(Guid), nameof(Guid.NewGuid)),
        (typeof(Guid), nameof(Guid.CreateVersion7)),
        (typeof(JsonFunctions), nameof(JsonFunctions.Shuffle))
    ];

    public static ComputedScriptFacts FactsOfAComputedScript(this ScriptAnalysis analysis, ScriptContextSchema schema)
    {
        var nodes = ScriptAst.NodesInSourceOrder(analysis.Ast);
        RejectAwaitingInAComputed(nodes);
        var calls = nodes.OfType<MethodCallNode>().ToArray();
        var properties = nodes.OfType<PropertyAccessNode>().ToArray();
        return new ComputedScriptFacts(
            UsesTime: properties.Any(IsTheContextTime),
            ReadsPreviousValueClockOrRandomness: nodes.OfType<VariableReferenceNode>().Any(IsThePreviousValue) || properties.Any(ReadsTheClock) || calls.Any(DrawsRandomness),
            TemporalSlotKeys: DistinctTemporalSlotKeysOf(calls),
            ReadVariablePaths: VariablePathsReadThrough(properties, schema),
            CalledFunctions: calls.NamesOfTheFunctionsCalledBy(schema));
    }

    public static ComputedScriptFacts FactsOfAnEffectBody(this ScriptAnalysis analysis, ScriptContextSchema schema) => new(
        UsesTime: false,
        ReadsPreviousValueClockOrRandomness: false,
        TemporalSlotKeys: [],
        ReadVariablePaths: [],
        CalledFunctions: ScriptAst.NodesInSourceOrder(analysis.Ast).OfType<MethodCallNode>().NamesOfTheFunctionsCalledBy(schema));

    static void RejectAwaitingInAComputed(IReadOnlyList<object> nodes)
    {
        if (nodes.OfType<AwaitNode>().Any())
        {
            throw new SignalStoreValidationException("A computed cannot await: it must return its value synchronously.");
        }
    }

    static IReadOnlyList<string> DistinctTemporalSlotKeysOf(IEnumerable<MethodCallNode> calls)
    {
        var keys = new List<string>();
        foreach (var key in calls.Where(IsATimeOperator).Select(call => LiteralFirstArgumentOf(call, "A Time operator")))
        {
            RejectAKeyWithAReservedSuffix(key);
            RejectAKeyUsedTwice(keys, key);
            keys.Add(key);
        }

        return keys;
    }

    static void RejectAKeyWithAReservedSuffix(string key)
    {
        if (TemporalSlotKeys.IsReservedForCompanionSlots(key))
        {
            throw new SignalStoreValidationException($"The time operator slot \"{key}\" ends with a suffix reserved for internal state: choose a key without it.");
        }
    }

    static void RejectAKeyUsedTwice(List<string> keys, string key)
    {
        if (keys.Contains(key, StringComparer.Ordinal))
        {
            throw new SignalStoreValidationException($"The time operator slot \"{key}\" is used twice: give every Time call its own key, such as \"heldFor1\" and \"heldFor2\".");
        }
    }

    static VariablePath[] VariablePathsReadThrough(IEnumerable<PropertyAccessNode> properties, ScriptContextSchema schema) =>
    [
        .. properties
            .Select(property => schema.VariableAccessedBy(property.Property)?.Path)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Select(VariablePath.ParseOrThrow)
    ];

    static bool IsATimeOperator(MethodCallNode call) => call.Method.DeclaringType == typeof(ScriptTime);

    static bool IsTheContextTime(PropertyAccessNode access) =>
        access.Property.DeclaringType == typeof(SpaceScriptContext) && access.Property.Name == nameof(SpaceScriptContext.Time);

    static bool ReadsTheClock(PropertyAccessNode access) =>
        ClockPropertiesByDeclaringType.Contains((access.Property.DeclaringType, access.Property.Name));

    static bool DrawsRandomness(MethodCallNode call) =>
        MethodsDrawingRandomness.Contains((call.Method.DeclaringType, call.Method.Name));

    static bool IsThePreviousValue(VariableReferenceNode reference) =>
        reference.Name == PreviousValueParameterName;

    public static string LiteralFirstArgumentOf(this MethodCallNode call, string operation) =>
        call.Arguments.FirstOrDefault() is { } first && WithoutConversions(first) is ConstantNode { Value: string name }
            ? name
            : throw new SignalStoreValidationException($"{operation} needs a literal name as its first argument so it can be validated.");

    static ExpressionNode WithoutConversions(ExpressionNode expression) =>
        expression is ConversionNode conversion ? WithoutConversions(conversion.Expression) : expression;
}
