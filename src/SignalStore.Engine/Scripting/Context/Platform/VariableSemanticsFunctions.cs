using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Semantics.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Scripting.Context.Platform;

public static class VariableSemanticsFunctions
{
    public static VariableSemantics Gauge(string unitCode) => new GaugeSemantics(MeasurementUnitHelpers.FindTheUnitWithTheCodeOrReject(unitCode));

    public static VariableSemantics Counter(string unitCode) => MeasurementUnitHelpers.FindTheUnitWithTheCodeOrReject(unitCode).Value is CumulativeMeasurementUnit cumulative
        ? new CounterSemantics(cumulative.Unit)
        : throw new SignalStoreValidationException($"'{unitCode}' does not accumulate, so a counter cannot use it.");

    public static VariableSemantics Rate(string unitCode) => MeasurementUnitHelpers.FindTheUnitWithTheCodeOrReject(unitCode).Value is RateMeasurementUnit rate
        ? new RateSemantics(rate.Unit)
        : throw new SignalStoreValidationException($"'{unitCode}' is not a rate, so a rate cannot use it.");
}
