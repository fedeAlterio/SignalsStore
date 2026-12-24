using System.Text.Json;
using SignalStore.Client.Values;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;

namespace SignalStore.Client.Tests;

public sealed class ReceivedValueTests
{
    static readonly DateTimeOffset Noon = new(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);
    static readonly Matrix3 SomeMatrix3 = new(1, 2, 3, 4, 5, 6, 7, 8, 9.5);
    static readonly Matrix4 SomeMatrix4 = new(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16.5);

    [Fact]
    public void Every_type_of_value_is_read_as_its_own_type()
    {
        ReadsBack(42, new IntegerValue(42));
        ReadsBack(20.5, new FloatValue(20.5));
        ReadsBack(double.NaN, new FloatValue(double.NaN));
        ReadsBack(double.NegativeInfinity, new FloatValue(double.NegativeInfinity));
        ReadsBack(75.5, new RangedFloatValue(75.5));
        ReadsBack(true, new BooleanValue(true));
        ReadsBack("warm \"enough\"", new StringValue("warm \"enough\""));
        ReadsBack("evening", new StringUnionValue("evening"));
        ReadsBack(new ColorValue(255, 180, 90, 128), new ColorValue(255, 180, 90, 128));
        ReadsBack(Noon, new DateTimeValue(Noon));
        ReadsBack(TimeSpan.FromMinutes(90), new TimeSpanValue(TimeSpan.FromMinutes(90)));
        ReadsBack(new Vector3D(1, 2, 3), new Vector3DValue(new Vector3D(1, 2, 3)));
        ReadsBack(new Quaternion(0, 1, 0, 0), new QuaternionValue(new Quaternion(0, 1, 0, 0)));
        ReadsBack(SomeMatrix3, new Matrix3Value(SomeMatrix3));
        ReadsBack(SomeMatrix4, new Matrix4Value(SomeMatrix4));
        ReadsBack<IReadOnlyList<string>>(["milk", "bread"], new ArrayValue([new StringValue("milk"), new StringValue("bread")]));
        ReadsBack<IReadOnlyList<Vector3D>>([new Vector3D(1, 2, 3)], new ArrayValue([new Vector3DValue(new Vector3D(1, 2, 3))]));
        ReadsBack(new Forecast("sunny", 24), JsonValue.Parse("""{"sky":"sunny","celsius":24}"""));
    }

    [Fact]
    public void The_runs_of_an_effect_are_read_as_their_own_type()
    {
        ReadsBack<EffectRuns>(EffectRunHistory.Create(Noon, 3), new EffectRunsValue(EffectRunHistory.Create(Noon, 3)));
        ReadsBack<EffectRuns>(NoEffectRunYet.Instance, new EffectRunsValue(NoEffectRunYet.Instance));
    }

    [Fact]
    public void The_firings_of_a_cron_job_are_read_as_their_own_type()
    {
        ReadsBack<CronJobFirings>(new LastCronJobFiring(Noon), new CronJobFiringsValue(new LastCronJobFiring(Noon)));
        ReadsBack<CronJobFirings>(NoCronJobFiringYet.Instance, new CronJobFiringsValue(NoCronJobFiringYet.Instance));
    }

    static void ReadsBack<T>(T expected, VariableValue sentByTheServer)
    {
        var json = JsonElement.Parse(sentByTheServer.ToJson());

        Assert.Equal(expected, new ReceivedValue(json).Deserialize<T>());
        Assert.True(JsonElement.DeepEquals(json, ValueToWrite.Create(VariablePath.ParseOrThrow("home.value"), expected).Value));
    }

    sealed record Forecast(string Sky, int Celsius);
}
