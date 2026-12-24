using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public readonly record struct PageRange
{
    public const int MaximumTake = 500;
    public const int DefaultTake = 50;

    PageRange(int skip, int take)
    {
        Skip = skip;
        Take = take;
    }

    public int Skip { get; }

    public int Take { get; }

    public static PageRange CreateOrReject(int skip, int take) =>
        skip >= 0 && take is > 0 and <= MaximumTake
            ? new PageRange(skip, take)
            : throw new SignalStoreValidationException($"A page skips 0 or more variables and takes 1 to {MaximumTake}, received skip {skip} and take {take}.");
}
