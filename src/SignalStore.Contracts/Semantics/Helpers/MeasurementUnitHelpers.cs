using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Semantics.Helpers;

public static class MeasurementUnitHelpers
{
    static readonly TimeSpan OneHour = TimeSpan.FromHours(1);
    static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

    public static IReadOnlyList<MeasurementUnit> EveryUnit { get; } =
    [
        .. Enum.GetValues<CumulativeUnit>().Select(unit => (MeasurementUnit)new CumulativeMeasurementUnit(unit)),
        .. Enum.GetValues<IntegrableRateUnit>().Select(unit => (MeasurementUnit)new RateMeasurementUnit(unit)),
        .. Enum.GetValues<LevelUnit>().Select(unit => (MeasurementUnit)new LevelMeasurementUnit(unit))
    ];

    public static MeasurementUnit FindTheUnitWithTheCodeOrReject(string unitCode)
    {
        foreach (var unit in EveryUnit)
        {
            if (unit.Description.Code == unitCode)
            {
                return unit;
            }
        }

        throw new SignalStoreValidationException($"'{unitCode}' is not a known unit. Known units: {string.Join(", ", EveryUnit.Select(static unit => unit.Description.Code))}.");
    }

    extension(MeasurementUnit unit)
    {
        public MeasurementUnitDescription Description => unit.Value switch
        {
            CumulativeMeasurementUnit cumulative => cumulative.Unit.Description,
            RateMeasurementUnit rate => rate.Unit.Description,
            LevelMeasurementUnit level => level.Unit.Description,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit.Value, "Unknown measurement unit.")
        };
    }

    extension(CumulativeUnit unit)
    {
        public MeasurementUnitDescription Description => unit switch
        {
            CumulativeUnit.WattHour => DescribeScaledUnit("Wh", UnitDimension.Energy, 1),
            CumulativeUnit.KilowattHour => DescribeScaledUnit("kWh", UnitDimension.Energy, 1000),
            CumulativeUnit.MegawattHour => DescribeScaledUnit("MWh", UnitDimension.Energy, 1_000_000),
            CumulativeUnit.Joule => DescribeScaledUnit("J", UnitDimension.Energy, 1.0 / 3600),
            CumulativeUnit.Liter => DescribeScaledUnit("L", UnitDimension.Volume, 1),
            CumulativeUnit.CubicMeter => DescribeScaledUnit("m3", UnitDimension.Volume, 1000),
            CumulativeUnit.Kilogram => DescribeScaledUnit("kg", UnitDimension.Mass, 1),
            CumulativeUnit.Tonne => DescribeScaledUnit("t", UnitDimension.Mass, 1000),
            CumulativeUnit.Piece => DescribeScaledUnit("pz", UnitDimension.Count, 1),
            CumulativeUnit.Cycle => DescribeScaledUnit("cicli", UnitDimension.Count, 1),
            CumulativeUnit.Second => DescribeScaledUnit("s", UnitDimension.Time, 1),
            CumulativeUnit.Hour => DescribeScaledUnit("h", UnitDimension.Time, 3600),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown cumulative unit.")
        };
    }

    extension(IntegrableRateUnit unit)
    {
        public MeasurementUnitDescription Description => unit switch
        {
            IntegrableRateUnit.Watt => DescribeScaledUnit("W", UnitDimension.Power, 1),
            IntegrableRateUnit.Kilowatt => DescribeScaledUnit("kW", UnitDimension.Power, 1000),
            IntegrableRateUnit.Megawatt => DescribeScaledUnit("MW", UnitDimension.Power, 1_000_000),
            IntegrableRateUnit.LiterPerMinute => DescribeScaledUnit("L/min", UnitDimension.VolumeFlow, 1),
            IntegrableRateUnit.CubicMeterPerHour => DescribeScaledUnit("m3/h", UnitDimension.VolumeFlow, 1000),
            IntegrableRateUnit.KilogramPerHour => DescribeScaledUnit("kg/h", UnitDimension.MassFlow, 1),
            IntegrableRateUnit.TonnePerHour => DescribeScaledUnit("t/h", UnitDimension.MassFlow, 1000),
            IntegrableRateUnit.PiecesPerHour => DescribeScaledUnit("pz/h", UnitDimension.CountRate, 1),
            IntegrableRateUnit.PiecesPerMinute => DescribeScaledUnit("pz/min", UnitDimension.CountRate, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown rate unit.")
        };

        public RateIntegral Integral => unit switch
        {
            IntegrableRateUnit.Watt => new RateIntegral(OneHour, CumulativeUnit.WattHour),
            IntegrableRateUnit.Kilowatt => new RateIntegral(OneHour, CumulativeUnit.KilowattHour),
            IntegrableRateUnit.Megawatt => new RateIntegral(OneHour, CumulativeUnit.MegawattHour),
            IntegrableRateUnit.LiterPerMinute => new RateIntegral(OneMinute, CumulativeUnit.Liter),
            IntegrableRateUnit.CubicMeterPerHour => new RateIntegral(OneHour, CumulativeUnit.CubicMeter),
            IntegrableRateUnit.KilogramPerHour => new RateIntegral(OneHour, CumulativeUnit.Kilogram),
            IntegrableRateUnit.TonnePerHour => new RateIntegral(OneHour, CumulativeUnit.Tonne),
            IntegrableRateUnit.PiecesPerHour => new RateIntegral(OneHour, CumulativeUnit.Piece),
            IntegrableRateUnit.PiecesPerMinute => new RateIntegral(OneMinute, CumulativeUnit.Piece),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown rate unit.")
        };
    }

    extension(LevelUnit unit)
    {
        public MeasurementUnitDescription Description => unit switch
        {
            LevelUnit.Kelvin => DescribeScaledUnit("K", UnitDimension.Temperature, 1),
            LevelUnit.Celsius => new MeasurementUnitDescription("Cel", UnitDimension.Temperature, new ScaleAndOffsetToBaseUnit(1, 273.15)),
            LevelUnit.Bar => DescribeScaledUnit("bar", UnitDimension.Pressure, 100_000),
            LevelUnit.Pascal => DescribeScaledUnit("Pa", UnitDimension.Pressure, 1),
            LevelUnit.Percent => DescribeScaledUnit("%", UnitDimension.Percent, 1),
            LevelUnit.Dimensionless => DescribeScaledUnit("1", UnitDimension.Dimensionless, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown level unit.")
        };
    }

    static MeasurementUnitDescription DescribeScaledUnit(string code, UnitDimension dimension, double factor) =>
        new(code, dimension, new ScaleToBaseUnit(factor));
}
