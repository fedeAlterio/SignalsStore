using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace SignalStore.HttpContracts.Json;

public static class NullElementsRejectedInEveryList
{
    public static void Apply(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }

        var lists = type.Properties.Where(static property => property.Get is not null && typeof(IEnumerable).IsAssignableFrom(property.PropertyType) && property.PropertyType != typeof(string)).ToList();
        if (lists.Count > 0)
        {
            type.OnDeserialized = body => RejectNullElements(body, lists);
        }
    }

    static void RejectNullElements(object body, IReadOnlyList<JsonPropertyInfo> lists)
    {
        foreach (var list in lists)
        {
            if (list.Get!(body) is IEnumerable elements && elements.Cast<object?>().Contains(null))
            {
                throw new JsonException($"'{list.Name}' holds a null element.");
            }
        }
    }
}
