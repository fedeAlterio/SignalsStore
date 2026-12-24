using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.HttpContracts.Json.Converters;

namespace SignalStore.HttpContracts.Json;

public static class SignalStoreJsonOptions
{
    public static JsonSerializerOptions RejectingUnknownProperties { get; } = Create(JsonUnmappedMemberHandling.Disallow, JsonNumberHandling.Strict);

    public static JsonSerializerOptions IgnoringUnknownProperties { get; } = Create(JsonUnmappedMemberHandling.Skip, JsonNumberHandling.AllowNamedFloatingPointLiterals);

    static JsonSerializerOptions Create(JsonUnmappedMemberHandling unknownProperties, JsonNumberHandling numbers)
    {
        var options = OptionsWithTheCommonConverters(unknownProperties, numbers);
        foreach (var converter in VariableValueConverters.ForEveryTypeWithItsOwnJsonShape)
        {
            options.Converters.Add(converter);
        }

        return options;
    }

    static JsonSerializerOptions OptionsWithTheCommonConverters(JsonUnmappedMemberHandling unknownProperties, JsonNumberHandling numbers) => new(JsonSerializerDefaults.Web)
    {
        AllowOutOfOrderMetadataProperties = true,
        NumberHandling = numbers,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = unknownProperties,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { NullElementsRejectedInEveryList.Apply } },
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
            new InstantConverter(),
            new VariableValueWritingConverter(),
            new VariableValueTypeConverter(),
            new VariableSemanticsConverter(),
            new ParsedTextConverter<SpaceName>(SpaceName.ParseOrThrow, static name => name.Text),
            new ParsedTextConverter<VariablePath>(VariablePath.ParseOrThrow, static path => path.Text),
            new ParsedTextConverter<FunctionName>(FunctionName.ParseOrThrow, static name => name.Text),
            new ParsedTextConverter<FunctionParameterName>(FunctionParameterName.ParseOrThrow, static name => name.Text),
            new ParsedTextConverter<ActionName>(ActionName.ParseOrThrow, static name => name.Text),
            new ParsedTextConverter<ActionParameterName>(ActionParameterName.ParseOrThrow, static name => name.Text)
        }
    };
}
