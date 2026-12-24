using System.Text.Json;
using SignalStore.Contracts.Validation;

namespace SignalStore.HttpContracts.Json.Helpers;

public static class EnumNameHelpers
{
    public static string NameOnTheWire<TName>(this TName name) where TName : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(name.ToString());

    public static TName ReadTheNameOrReject<TName>(this string text, string whatItNames) where TName : struct, Enum
    {
        var namesOnTheWire = Enum.GetValues<TName>().ToDictionary(static name => name.NameOnTheWire());
        return namesOnTheWire.TryGetValue(text, out var name)
            ? name
            : throw new SignalStoreValidationException($"'{text}' is not {whatItNames}: use one of {string.Join(", ", namesOnTheWire.Keys)}.");
    }
}
