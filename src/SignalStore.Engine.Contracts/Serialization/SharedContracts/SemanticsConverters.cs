using SignalStore.Contracts.Semantics;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class CumulativeMeasurementUnitConverter() : OneMemberContractConverter<CumulativeMeasurementUnit, CumulativeUnit>(static measurement => measurement.Unit, static unit => new CumulativeMeasurementUnit(unit));

[RegisterConverter, RegisterCopier]
public sealed class RateMeasurementUnitConverter() : OneMemberContractConverter<RateMeasurementUnit, IntegrableRateUnit>(static measurement => measurement.Unit, static unit => new RateMeasurementUnit(unit));

[RegisterConverter, RegisterCopier]
public sealed class LevelMeasurementUnitConverter() : OneMemberContractConverter<LevelMeasurementUnit, LevelUnit>(static measurement => measurement.Unit, static unit => new LevelMeasurementUnit(unit));

[RegisterConverter, RegisterCopier]
public sealed class UnspecifiedSemanticsConverter : MemberlessContractConverter<UnspecifiedSemantics>;

[RegisterConverter, RegisterCopier]
public sealed class GaugeSemanticsConverter() : OneMemberContractConverter<GaugeSemantics, MeasurementUnit>(static semantics => semantics.Unit, static unit => new GaugeSemantics(unit));

[RegisterConverter, RegisterCopier]
public sealed class CounterSemanticsConverter() : OneMemberContractConverter<CounterSemantics, CumulativeUnit>(static semantics => semantics.Unit, static unit => new CounterSemantics(unit));

[RegisterConverter, RegisterCopier]
public sealed class RateSemanticsConverter() : OneMemberContractConverter<RateSemantics, IntegrableRateUnit>(static semantics => semantics.Unit, static unit => new RateSemantics(unit));
