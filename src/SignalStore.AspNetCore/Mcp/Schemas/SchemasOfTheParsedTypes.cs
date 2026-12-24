using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values;

namespace SignalStore.AspNetCore.Mcp.Schemas;

public static class SchemasOfTheParsedTypes
{
    static readonly Dictionary<Type, string> SchemaByType = new()
    {
        [typeof(SpaceName)] = """{"type":"string","pattern":"^[a-z0-9-]{1,63}$"}""",
        [typeof(VariablePath)] = """{"type":"string","description":"Dotted path, such as room1.heater.temperature."}""",
        [typeof(FunctionName)] = """{"type":"string"}""",
        [typeof(FunctionParameterName)] = """{"type":"string"}""",
        [typeof(ActionName)] = """{"type":"string"}""",
        [typeof(ActionParameterName)] = """{"type":"string"}""",
        [typeof(DateTimeOffset)] = """{"type":"string","description":"Instant in ISO 8601 with its offset, such as 2026-01-31T08:00:00Z."}""",
        [typeof(TimeSpan)] = """{"type":"string","description":"Duration as [days.]hours:minutes:seconds, such as 00:00:30."}""",
        [typeof(VariableValueType)] = """
            {
              "type": "object",
              "description": "The type of a value. stringUnion needs allowedValues, rangedFloat needs min and max, array needs elementType (another type). cronJobFirings is only for a namespace variable of a function.",
              "properties": {
                "kind": {"type":"string","enum":["integer","float","boolean","string","color","vector3D","stringUnion","array","dateTime","timeSpan","rangedFloat","json","quaternion","matrix3","matrix4","cronJobFirings"]},
                "allowedValues": {"type":"array","items":{"type":"string"}},
                "min": {"type":"number"},
                "max": {"type":"number"},
                "elementType": {"type":"object"}
              },
              "required": ["kind"]
            }
            """,
        [typeof(VariableSemantics)] = """
            {
              "type": "object",
              "description": "What the numbers of a series mean. gauge, counter and rate need a unit code of list_units; only numeric variables have one.",
              "properties": {
                "kind": {"type":"string","enum":["unspecified","gauge","counter","rate"]},
                "unit": {"type":"string"}
              },
              "required": ["kind"]
            }
            """
    };

    public static JsonNode DescribeTheParsedTypes(AIJsonSchemaCreateContext context, JsonNode schema)
    {
        var type = Nullable.GetUnderlyingType(context.TypeInfo.Type) ?? context.TypeInfo.Type;
        if (type == typeof(JsonElement))
        {
            return AnyJsonValue(schema);
        }

        return SchemaByType.TryGetValue(type, out var described) ? WithTheDescriptionOf(schema, JsonNode.Parse(described)!.AsObject()) : schema;
    }

    static JsonNode AnyJsonValue(JsonNode schema) =>
        WithTheDescriptionOf(schema, JsonNode.Parse("""{"type":["string","number","boolean","object","array","null"]}""")!.AsObject());

    static JsonObject WithTheDescriptionOf(JsonNode schema, JsonObject described)
    {
        if (schema is JsonObject original && original["description"] is { } description)
        {
            described["description"] = description.DeepClone();
        }

        return described;
    }
}
