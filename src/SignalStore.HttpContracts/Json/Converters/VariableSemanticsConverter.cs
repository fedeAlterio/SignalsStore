using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Semantics.Helpers;
using SignalStore.Contracts.Validation;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class VariableSemanticsConverter : JsonConverter<VariableSemantics>
{
    const string UnitProperty = "unit";

    public override VariableSemantics Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var json = JsonDocument.ParseValue(ref reader);
        var semantics = json.RootElement;
        return semantics.ReadTheKind("semantics") switch
        {
            "unspecified" => UnspecifiedSemantics.Instance,
            "gauge" => new GaugeSemantics(ReadTheUnit(semantics)),
            "counter" => ReadTheUnit(semantics).Value is CumulativeMeasurementUnit cumulative ? new CounterSemantics(cumulative.Unit) : throw UnitOfAnotherSemantics("counter", "a cumulative unit, such as kWh"),
            "rate" => ReadTheUnit(semantics).Value is RateMeasurementUnit rate ? new RateSemantics(rate.Unit) : throw UnitOfAnotherSemantics("rate", "a rate unit, such as kW"),
            var unknown => throw new SignalStoreValidationException($"'{unknown}' is not a kind of semantics: use unspecified, gauge, counter or rate.")
        };
    }

    public override void Write(Utf8JsonWriter writer, VariableSemantics value, JsonSerializerOptions options)
    {
        var (kind, unitCode) = Describe(value);
        writer.WriteStartObject();
        writer.WriteString(JsonElementReadingHelpers.KindProperty, kind);
        if (unitCode is not null)
        {
            writer.WriteString(UnitProperty, unitCode);
        }

        writer.WriteEndObject();
    }

    static (string Kind, string? UnitCode) Describe(VariableSemantics semantics) => semantics.Value switch
    {
        UnspecifiedSemantics => ("unspecified", null),
        GaugeSemantics gauge => ("gauge", gauge.Unit.Description.Code),
        CounterSemantics counter => ("counter", counter.Unit.Description.Code),
        RateSemantics rate => ("rate", rate.Unit.Description.Code),
        _ => throw new ArgumentOutOfRangeException(nameof(semantics), semantics.Value, "The semantics must hold one of their cases.")
    };

    static MeasurementUnit ReadTheUnit(JsonElement semantics) => MeasurementUnitHelpers.FindTheUnitWithTheCodeOrReject(semantics.ReadAText(UnitProperty));

    static SignalStoreValidationException UnitOfAnotherSemantics(string kind, string expectedUnit) => new($"A {kind} needs {expectedUnit}.");
}
