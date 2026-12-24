namespace SignalStore.Contracts.Semantics;

public union MeasurementUnit(CumulativeMeasurementUnit, RateMeasurementUnit, LevelMeasurementUnit);

public sealed record CumulativeMeasurementUnit(CumulativeUnit Unit);

public sealed record RateMeasurementUnit(IntegrableRateUnit Unit);

public sealed record LevelMeasurementUnit(LevelUnit Unit);

public union ConversionToBaseUnit(ScaleToBaseUnit, ScaleAndOffsetToBaseUnit);

public sealed record ScaleToBaseUnit(double Factor);

public sealed record ScaleAndOffsetToBaseUnit(double Factor, double Offset);

public sealed record RateIntegral(TimeSpan IntegrationPeriod, CumulativeUnit Result);

public sealed record MeasurementUnitDescription(string Code, UnitDimension Dimension, ConversionToBaseUnit ConversionToBase);
