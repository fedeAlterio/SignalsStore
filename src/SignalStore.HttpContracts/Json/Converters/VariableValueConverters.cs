using System.Text.Json.Serialization;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;

namespace SignalStore.HttpContracts.Json.Converters;

public static class VariableValueConverters
{
    public static IReadOnlyList<JsonConverter> ForEveryTypeWithItsOwnJsonShape { get; } =
    [
        new ParsedTextConverter<ColorValue>(ColorValue.FromHex, static color => color.ToHex()),
        new ConverterThroughItsJsonShape<Vector3D, Vector3DShape>(static shape => new Vector3D(shape.X, shape.Y, shape.Z), static vector => new Vector3DShape(vector.X, vector.Y, vector.Z)),
        new ConverterThroughItsJsonShape<Quaternion, QuaternionShape>(static shape => new Quaternion(shape.X, shape.Y, shape.Z, shape.W), static quaternion => new QuaternionShape(quaternion.X, quaternion.Y, quaternion.Z, quaternion.W)),
        new ConverterThroughItsJsonShape<Matrix3, double[]>(Matrix3.FromRowMajor, static matrix => matrix.ToRowMajor()),
        new ConverterThroughItsJsonShape<Matrix4, double[]>(Matrix4.FromRowMajor, static matrix => matrix.ToRowMajor()),
        new ConverterThroughItsJsonShape<EffectRuns, EffectRunsShape>(RunsIn, ShapeOf),
        new ConverterThroughItsJsonShape<CronJobFirings, CronJobFiringsShape>(FiringsIn, ShapeOf)
    ];

    static EffectRuns RunsIn(EffectRunsShape shape)
    {
        if (shape.LastRunAt is { } lastRunAt)
        {
            return EffectRunHistory.Create(lastRunAt, shape.RunCount);
        }

        return NoEffectRunYet.Instance;
    }

    static EffectRunsShape ShapeOf(EffectRuns runs) => runs switch
    {
        EffectRunHistory ran => new EffectRunsShape(ran.RunCount, ran.LastRunAt),
        NoEffectRunYet => new EffectRunsShape(0, null)
    };

    static CronJobFirings FiringsIn(CronJobFiringsShape shape)
    {
        if (shape.FiredAt is { } firedAt)
        {
            return new LastCronJobFiring(firedAt);
        }

        return NoCronJobFiringYet.Instance;
    }

    static CronJobFiringsShape ShapeOf(CronJobFirings firings) => firings switch
    {
        LastCronJobFiring fired => new CronJobFiringsShape(fired.FiredAt),
        NoCronJobFiringYet => new CronJobFiringsShape(null)
    };

    sealed record Vector3DShape(double X, double Y, double Z);

    sealed record QuaternionShape(double X, double Y, double Z, double W);

    sealed record EffectRunsShape(int RunCount, DateTimeOffset? LastRunAt);

    sealed record CronJobFiringsShape(DateTimeOffset? FiredAt);
}
