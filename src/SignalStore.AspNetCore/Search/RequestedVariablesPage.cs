using Microsoft.AspNetCore.Mvc;

namespace SignalStore.AspNetCore.Search;

public readonly record struct RequestedVariablesPage(
    [FromQuery] string? Text,
    [FromQuery] string[]? Types,
    [FromQuery] string[]? Kinds,
    [FromQuery] string[]? Tags,
    [FromQuery] string? Order,
    [FromQuery] int? Skip,
    [FromQuery] int? Take);
