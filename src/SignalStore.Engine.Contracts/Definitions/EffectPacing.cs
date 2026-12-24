using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions;

public union EffectPacing(UnpacedEffect, ThrottledEffect, DebouncedEffect);

[GenerateSerializer]
public sealed record UnpacedEffect
{
    public static UnpacedEffect Instance { get; } = new();
}

[GenerateSerializer]
public sealed record ThrottledEffect
{
    ThrottledEffect(TimeSpan window, ThrottleEdges edges)
    {
        Window = window;
        Edges = edges;
    }

    [Id(0)] public TimeSpan Window { get; }

    [Id(1)] public ThrottleEdges Edges { get; }

    public static ThrottledEffect Create(TimeSpan window, ThrottleEdges edges)
    {
        PacingWindowRules.RejectAWindowOutsideTheAllowedRange(window);
        if (!Enum.IsDefined(edges))
        {
            throw new SignalStoreValidationException($"{(int)edges} is not a throttle edge: use Leading, Trailing or LeadingAndTrailing.");
        }

        return new ThrottledEffect(window, edges);
    }
}

[GenerateSerializer]
public sealed record DebouncedEffect
{
    DebouncedEffect(TimeSpan window) => Window = window;

    [Id(0)] public TimeSpan Window { get; }

    public static DebouncedEffect Create(TimeSpan window)
    {
        PacingWindowRules.RejectAWindowOutsideTheAllowedRange(window);
        return new DebouncedEffect(window);
    }
}

public static class PacingWindowRules
{
    public static readonly TimeSpan MaximumWindow = TimeSpan.FromDays(366);

    public static void RejectAWindowOutsideTheAllowedRange(TimeSpan window)
    {
        if (window <= TimeSpan.Zero || window > MaximumWindow)
        {
            throw new SignalStoreValidationException($"A pacing window must be longer than zero and at most {MaximumWindow.TotalDays} days, received {window}.");
        }
    }
}
