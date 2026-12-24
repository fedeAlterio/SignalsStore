namespace SignalStore.Engine.Contracts.Spaces;

[GenerateSerializer]
public sealed record FunctionCatalogVersion([property: Id(0)] long Number)
{
    public static FunctionCatalogVersion First { get; } = new(0);

    public FunctionCatalogVersion Next() => new(Number + 1);

    public bool IsNewerThan(FunctionCatalogVersion other) => Number > other.Number;
}
