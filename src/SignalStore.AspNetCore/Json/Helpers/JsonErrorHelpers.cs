using System.Text.Json;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.AspNetCore.Json.Helpers;

public static class JsonErrorHelpers
{
    public static string DescribeWithItsPlaceIn(this JsonException invalid, string document) =>
        invalid.Path is { } path && !invalid.Message.Contains(path, StringComparison.Ordinal)
            ? $"{document} is not valid at {path}: {invalid.Message}"
            : $"{document} is not valid: {invalid.Message}";

    public static string DescribeTheMissingKindIn(this NotSupportedException missingKind, string document) =>
        $"{document} is not valid: an object needs its '{JsonElementReadingHelpers.KindProperty}'. {missingKind.Message}";
}
