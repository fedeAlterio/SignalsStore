using System.Globalization;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Search;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.Client.Variables;

public sealed record VariablesPageQuery
{
    public string Text { get; init; } = "";

    public IReadOnlyList<VariableKindName> Kinds { get; init; } = [];

    public IReadOnlyList<string> Types { get; init; } = [];

    public IReadOnlyList<string> Tags { get; init; } = [];

    public VariableOrder Order { get; init; } = VariableOrder.CreatedAt;

    public int Skip { get; init; }

    public int? Take { get; init; }

    internal IEnumerable<(string Name, string? Value)> ToParameters() =>
    [
        ("text", Text),
        .. Kinds.Select(static kind => ("kinds", (string?)kind.NameOnTheWire())),
        .. Types.Select(static type => ("types", (string?)type)),
        .. Tags.Select(static tag => ("tags", (string?)tag)),
        ("order", Order.NameOnTheWire()),
        ("skip", Skip.ToString(CultureInfo.InvariantCulture)),
        ("take", Take?.ToString(CultureInfo.InvariantCulture))
    ];
}
