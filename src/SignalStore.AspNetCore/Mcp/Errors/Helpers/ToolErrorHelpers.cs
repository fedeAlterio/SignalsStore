using System.Text.Json;
using SignalStore.AspNetCore.Errors.Helpers;
using SignalStore.AspNetCore.Json.Helpers;

namespace SignalStore.AspNetCore.Mcp.Errors.Helpers;

public static class ToolErrorHelpers
{
    const string WhatIsNotValid = "An argument";

    public static string? ReasonForTheAgentOrNull(this Exception exception) => exception switch
    {
        JsonException invalid => invalid.DescribeWithItsPlaceIn(WhatIsNotValid),
        NotSupportedException missingKind => missingKind.DescribeTheMissingKindIn(WhatIsNotValid),
        ArgumentException argument when argument.IsAMissingArgument() => argument.Message,
        _ => exception.StatusCodeForTheCallerOrNull() is null ? null : exception.MessageForTheCaller()
    };

    static bool IsAMissingArgument(this ArgumentException exception) => exception.GetType() == typeof(ArgumentException);
}
