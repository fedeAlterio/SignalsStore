using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Semantics.Helpers;
using SignalStore.HttpContracts.Units.Dtos;

namespace SignalStore.AspNetCore.Units.Helpers;

public static class UnitJsonHelpers
{
    public static UnitsJson EveryUnit { get; } = new([.. MeasurementUnitHelpers.EveryUnit.Select(static unit => new UnitJson(unit.Description.Code, unit.Description.Dimension, SemanticsThatTake(unit)))]);

    static IReadOnlyList<string> SemanticsThatTake(MeasurementUnit unit) => unit.Value switch
    {
        CumulativeMeasurementUnit => ["gauge", "counter"],
        RateMeasurementUnit => ["gauge", "rate"],
        _ => ["gauge"]
    };
}
