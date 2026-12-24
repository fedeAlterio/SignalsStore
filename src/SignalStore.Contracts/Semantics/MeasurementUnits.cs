namespace SignalStore.Contracts.Semantics;

public enum CumulativeUnit
{
    WattHour,
    KilowattHour,
    MegawattHour,
    Joule,
    Liter,
    CubicMeter,
    Kilogram,
    Tonne,
    Piece,
    Cycle,
    Second,
    Hour
}

public enum IntegrableRateUnit
{
    Watt,
    Kilowatt,
    Megawatt,
    LiterPerMinute,
    CubicMeterPerHour,
    KilogramPerHour,
    TonnePerHour,
    PiecesPerHour,
    PiecesPerMinute
}

public enum LevelUnit
{
    Kelvin,
    Celsius,
    Bar,
    Pascal,
    Percent,
    Dimensionless
}

public enum UnitDimension
{
    Energy,
    Power,
    Volume,
    VolumeFlow,
    Mass,
    MassFlow,
    Count,
    CountRate,
    Time,
    Temperature,
    Pressure,
    Percent,
    Dimensionless
}
