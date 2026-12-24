using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Playground.Reader;

sealed record HomeReading(VariablePath Path, HomeValue Value);

union HomeValue(
    int,
    double,
    bool,
    string,
    string[],
    DateTimeOffset,
    TimeSpan,
    ColorValue,
    Vector3D,
    Quaternion,
    Matrix3,
    Matrix4,
    Forecast,
    EffectRuns,
    CronJobFirings);

sealed record Forecast(string Sky, int Celsius);
