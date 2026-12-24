using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Semantics.Helpers;

namespace SignalStore.Engine.Tests.Semantics;

public sealed class MeasurementUnitTests
{
    [Fact]
    public void Every_unit_has_a_distinct_code() =>
        Assert.Equal(MeasurementUnitHelpers.EveryUnit.Count, MeasurementUnitHelpers.EveryUnit.Select(unit => unit.Description.Code).Distinct(StringComparer.Ordinal).Count());

    [Fact]
    public void Every_rate_integrates_into_a_cumulative_unit_of_the_matching_dimension() =>
        Assert.All(Enum.GetValues<IntegrableRateUnit>(), rate =>
            Assert.Equal(ExpectedIntegralDimension(rate.Description.Dimension), rate.Integral.Result.Description.Dimension));

    [Fact]
    public void Celsius_converts_to_kelvin_with_an_offset() =>
        Assert.Equal(new ScaleAndOffsetToBaseUnit(1, 273.15), LevelUnit.Celsius.Description.ConversionToBase.Value);

    static UnitDimension ExpectedIntegralDimension(UnitDimension rateDimension) => rateDimension switch
    {
        UnitDimension.Power => UnitDimension.Energy,
        UnitDimension.VolumeFlow => UnitDimension.Volume,
        UnitDimension.MassFlow => UnitDimension.Mass,
        UnitDimension.CountRate => UnitDimension.Count,
        _ => throw new ArgumentOutOfRangeException(nameof(rateDimension), rateDimension, "Not a rate dimension.")
    };
}
