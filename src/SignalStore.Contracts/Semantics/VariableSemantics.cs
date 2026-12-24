namespace SignalStore.Contracts.Semantics;

public union VariableSemantics(UnspecifiedSemantics, GaugeSemantics, CounterSemantics, RateSemantics);

public sealed record UnspecifiedSemantics
{
    public static UnspecifiedSemantics Instance { get; } = new();
}

public sealed record GaugeSemantics(MeasurementUnit Unit);

public sealed record CounterSemantics(CumulativeUnit Unit);

public sealed record RateSemantics(IntegrableRateUnit Unit);
