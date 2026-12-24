using System.Globalization;
using System.Reflection;
using ScriptFoundry;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Semantics;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;
using SignalStore.Engine.Scripting.Functions;
using SignalStore.Engine.Scripting.Values;

namespace SignalStore.Engine.Scripting.Compilation;

public static class ScriptCompilerConfiguration
{
    static readonly (string Alias, Type Type)[] TypeAliases =
    [
        ("JsonValue", typeof(JsonScriptValue)),
        ("Vector3D", typeof(Vector3D)),
        ("Quaternion", typeof(Quaternion)),
        ("Matrix3", typeof(Matrix3)),
        ("Matrix4", typeof(Matrix4)),
        ("CultureInfo", typeof(CultureInfo)),
        ("NamespaceCreationSettings", typeof(NamespaceCreationSettings)),
        ("VariableCreationSettings", typeof(VariableCreationSettings)),
        ("ComputedCreationSettings", typeof(ComputedCreationSettings)),
        ("EffectCreationSettings", typeof(EffectCreationSettings)),
        ("CronJobCreationSettings", typeof(CronJobCreationSettings)),
        ("CronRecovery", typeof(CronRecovery)),
        ("ThrottleEdges", typeof(ThrottleEdges))
    ];

    static readonly (string Alias, Type Type)[] StaticApis =
    [
        ("Math", typeof(Math)),
        ("Convert", typeof(Convert)),
        ("Color", typeof(ColorFunctions)),
        ("Json", typeof(JsonFunctions)),
        ("Orientation", typeof(OrientationFunctions)),
        ("Calc", typeof(CalcFunctions)),
        ("Series", typeof(SeriesFunctions)),
        ("ComputedBody", typeof(ComputedBody)),
        ("EffectBody", typeof(EffectBody)),
        ("VariableValue", typeof(VariableValueFunctions)),
        ("Semantics", typeof(VariableSemanticsFunctions)),
        ("Pacing", typeof(EffectPacingFunctions)),
        ("ValuesPersistence", typeof(ValuesPersistenceFunctions))
    ];

    static readonly MethodInfo[] PrimitiveToStringMethods =
    [
        .. new[] { typeof(int), typeof(long), typeof(double), typeof(bool) }.SelectMany(ToStringMethodsOf)
    ];

    static readonly MethodInfo CultureByName = typeof(CultureInfo).GetMethod(nameof(CultureInfo.GetCultureInfo), [typeof(string)])!;
    static readonly PropertyInfo InvariantCulture = typeof(CultureInfo).GetProperty(nameof(CultureInfo.InvariantCulture))!;

    public static IReadOnlyList<string> NamesReservedForTypesAndApis { get; } = [.. TypeAliases.Select(alias => alias.Alias), .. StaticApis.Select(api => api.Alias)];

    public static SafeCompiler Create(IEnumerable<ScriptContextSchema> schemas)
    {
        var builder = AllowTheTypesEveryScriptSees(new SafeCompilerConfigurationBuilder()).WithOptions(OptionsWithTheScriptLimits());
        AllowThePrimitiveToStringMethods(builder);
        AddTheTypeAliases(builder);
        AddTheStaticApis(builder);
        AllowTheGeneratedContextTypesOf(builder, schemas);
        return new SafeCompiler(builder.Build());
    }

    static SafeCompilerConfigurationBuilder AllowTheTypesEveryScriptSees(SafeCompilerConfigurationBuilder builder) => builder
        .AllowType<object>()
        .AllowType<string>(TypeAccess.PublicMembers)
        .AllowType<IFormatProvider>()
        .AllowType<CultureInfo>()
        .AllowProperty(InvariantCulture)
        .AllowMethod(CultureByName)
        .AllowType<SpaceScriptContext>(TypeAccess.PublicMembers)
        .AllowType<SpaceEffectScriptContext>(TypeAccess.PublicMembers)
        .AllowType<SpaceActionScriptContext>(TypeAccess.PublicMembers)
        .AllowType<FunctionBodyScriptContext>(TypeAccess.PublicMembers)
        .AllowType<EffectFunctionBodyScriptContext>(TypeAccess.PublicMembers)
        .AllowType<Func<object>>()
        .AllowType<Func<ValueTask>>()
        .AllowType<EffectPlatform>(TypeAccess.PublicMembers)
        .AllowType<ActionPlatform>(TypeAccess.PublicMembers)
        .AllowType<ValueTask>()
        .AllowType<ValueTask<int>>()
        .AllowType<ValueTask<double>>()
        .AllowType<ValueTask<bool>>()
        .AllowType<ValueTask<string>>()
        .AllowType<ValueTask<Vector3D>>()
        .AllowType<ValueTask<Quaternion>>()
        .AllowType<ValueTask<Matrix3>>()
        .AllowType<ValueTask<Matrix4>>()
        .AllowType<ValueTask<DateTimeOffset>>()
        .AllowType<ValueTask<TimeSpan>>()
        .AllowType<ValueTask<JsonScriptValue>>()
        .AllowType<ValueTask<List<object>>>()
        .AllowType<NamespaceCreationSettings>(TypeAccess.PublicMembers)
        .AllowType<VariableCreationSettings>(TypeAccess.PublicMembers)
        .AllowType<VariableStartValue>()
        .AllowType<ComputedCreationSettings>(TypeAccess.PublicMembers)
        .AllowType<EffectCreationSettings>(TypeAccess.PublicMembers)
        .AllowType<CronJobCreationSettings>(TypeAccess.PublicMembers)
        .AllowType<CronRecovery>(TypeAccess.PublicMembers)
        .AllowType<ThrottleEdges>(TypeAccess.PublicMembers)
        .AllowType<EffectPacing>()
        .AllowType<ValuesPersistenceChoice>()
        .AllowType<ComputedBodyFromAFunction>()
        .AllowType<EffectBodyFromAFunction>()
        .AllowType<VariableSemantics>()
        .AllowType<List<string>>(TypeAccess.PublicMembers)
        .AllowType<IReadOnlyList<string>>()
        .AllowType<ScriptTime>(TypeAccess.PublicMembers)
        .AllowType<Instant>(TypeAccess.PublicMembers)
        .AllowType<Elapsed>(TypeAccess.PublicMembers)
        .AllowType<JsonScriptValue>(TypeAccess.PublicMembers)
        .AllowType<List<object>>(TypeAccess.PublicMembers)
        .AllowType<DateTimeOffset>(TypeAccess.PublicMembers)
        .AllowType<DateTime>(TypeAccess.PublicMembers)
        .AllowType<TimeSpan>(TypeAccess.PublicMembers)
        .AllowType<Guid>(TypeAccess.PublicMembers)
        .AllowType<Vector3D>(TypeAccess.PublicMembers)
        .AllowType<Quaternion>(TypeAccess.PublicMembers)
        .AllowType<Matrix3>(TypeAccess.PublicMembers)
        .AllowType<Matrix4>(TypeAccess.PublicMembers)
        .AllowType<Func<double, double>>()
        .AllowType<Func<double, bool>>()
        .AllowType<Func<object, bool>>()
        .AllowType<Func<object, object>>()
        .AllowType<Func<object, object, object>>()
        .AllowType<Func<JsonScriptValue, bool>>()
        .AllowType<Func<JsonScriptValue, object>>();

    static SafeCompilerOptions OptionsWithTheScriptLimits() => new()
    {
        MaxSourceLength = ScriptLimits.MaximumSourceLength,
        MaxAstNodes = ScriptLimits.MaximumAstNodes,
        MaxAstDepth = ScriptLimits.MaximumAstDepth,
        MaxLoopIterationsAndLocalFunctionCalls = ScriptLimits.MaximumLoopIterationsAndLocalFunctionCallsPerRun,
        MaxLocalFunctionCallDepth = ScriptLimits.MaximumLocalFunctionCallDepth
    };

    static void AllowThePrimitiveToStringMethods(SafeCompilerConfigurationBuilder builder)
    {
        foreach (var method in PrimitiveToStringMethods)
        {
            builder.AllowMethod(method);
        }
    }

    static void AddTheTypeAliases(SafeCompilerConfigurationBuilder builder)
    {
        foreach (var (alias, type) in TypeAliases)
        {
            builder.WithTypeAlias(alias, type);
        }
    }

    static void AddTheStaticApis(SafeCompilerConfigurationBuilder builder)
    {
        foreach (var (alias, type) in StaticApis)
        {
            builder.AllowType(type, TypeAccess.PublicMembers).WithTypeAlias(alias, type);
        }
    }

    static void AllowTheGeneratedContextTypesOf(SafeCompilerConfigurationBuilder builder, IEnumerable<ScriptContextSchema> schemas)
    {
        foreach (var schema in schemas)
        {
            foreach (var type in schema.Types)
            {
                builder.AllowType(type, TypeAccess.PublicMembers);
            }

            AllowTheFunctionBodyTypesOf(builder, schema);
        }
    }

    static void AllowTheFunctionBodyTypesOf(SafeCompilerConfigurationBuilder builder, ScriptContextSchema schema)
    {
        if (schema.ContextType.BaseType is not { IsGenericType: true } context || PlatformTypeOfTheFunctionBodyContext(context.GetGenericTypeDefinition()) is not { } platform)
        {
            return;
        }

        var variables = context.GetGenericArguments()[0];
        builder
            .AllowType(context, TypeAccess.PublicMembers)
            .AllowType(platform.MakeGenericType(variables), TypeAccess.PublicMembers)
            .AllowType(typeof(FunctionBodyNamespace<>).MakeGenericType(variables), TypeAccess.PublicMembers);
    }

    static Type? PlatformTypeOfTheFunctionBodyContext(Type genericContext)
    {
        if (genericContext == typeof(ComputedBodyScriptContext<>))
        {
            return typeof(ComputedBodyPlatform<>);
        }

        return genericContext == typeof(EffectBodyScriptContext<>) ? typeof(EffectBodyPlatform<>) : null;
    }

    static IEnumerable<MethodInfo> ToStringMethodsOf(Type primitive) =>
        new[] { Type.EmptyTypes, [typeof(string)], [typeof(IFormatProvider)], [typeof(string), typeof(IFormatProvider)] }
            .Select(parameters => primitive.GetMethod(nameof(ToString), parameters))
            .OfType<MethodInfo>();
}
