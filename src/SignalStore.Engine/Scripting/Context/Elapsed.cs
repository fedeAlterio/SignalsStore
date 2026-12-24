using SignalStore.Engine.Tools;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Scripting.Context;

public readonly struct Elapsed
{
    readonly DateTimeOffset _now;
    readonly DateTimeOffset _since;
    readonly EarliestDueInstant _due;

    internal Elapsed(DateTimeOffset now, DateTimeOffset since, EarliestDueInstant due)
    {
        _now = now;
        _since = since;
        _due = due;
    }

    public static bool operator >=(Elapsed elapsed, TimeSpan span) => elapsed.HasReached(span);
    public static bool operator <=(Elapsed elapsed, TimeSpan span) => !elapsed.HasReached(span, extraTicks: 1);
    public static bool operator >(Elapsed elapsed, TimeSpan span) => elapsed.HasReached(span, extraTicks: 1);
    public static bool operator <(Elapsed elapsed, TimeSpan span) => !elapsed.HasReached(span);
    public static bool operator <=(TimeSpan span, Elapsed elapsed) => elapsed >= span;
    public static bool operator >=(TimeSpan span, Elapsed elapsed) => elapsed <= span;
    public static bool operator <(TimeSpan span, Elapsed elapsed) => elapsed > span;
    public static bool operator >(TimeSpan span, Elapsed elapsed) => elapsed < span;

    public static bool operator >=(Elapsed elapsed, double seconds) => elapsed >= seconds.SecondsSaturating();
    public static bool operator <=(Elapsed elapsed, double seconds) => elapsed <= seconds.SecondsSaturating();
    public static bool operator >(Elapsed elapsed, double seconds) => elapsed > seconds.SecondsSaturating();
    public static bool operator <(Elapsed elapsed, double seconds) => elapsed < seconds.SecondsSaturating();
    public static bool operator <=(double seconds, Elapsed elapsed) => elapsed >= seconds.SecondsSaturating();
    public static bool operator >=(double seconds, Elapsed elapsed) => elapsed <= seconds.SecondsSaturating();
    public static bool operator <(double seconds, Elapsed elapsed) => elapsed > seconds.SecondsSaturating();
    public static bool operator >(double seconds, Elapsed elapsed) => elapsed < seconds.SecondsSaturating();

    public static bool operator >=(Elapsed elapsed, int seconds) => elapsed >= TimeSpan.FromSeconds(seconds);
    public static bool operator <=(Elapsed elapsed, int seconds) => elapsed <= TimeSpan.FromSeconds(seconds);
    public static bool operator >(Elapsed elapsed, int seconds) => elapsed > TimeSpan.FromSeconds(seconds);
    public static bool operator <(Elapsed elapsed, int seconds) => elapsed < TimeSpan.FromSeconds(seconds);
    public static bool operator <=(int seconds, Elapsed elapsed) => elapsed >= TimeSpan.FromSeconds(seconds);
    public static bool operator >=(int seconds, Elapsed elapsed) => elapsed <= TimeSpan.FromSeconds(seconds);
    public static bool operator <(int seconds, Elapsed elapsed) => elapsed > TimeSpan.FromSeconds(seconds);
    public static bool operator >(int seconds, Elapsed elapsed) => elapsed < TimeSpan.FromSeconds(seconds);

    public override string ToString() => "elapsed";
    public override int GetHashCode() => 0;
    public override bool Equals(object? obj) => obj is Elapsed;

    bool HasReached(TimeSpan span, long extraTicks = 0) =>
        _due.Reached(_now, _since.PlusSaturating(span).PlusSaturating(TimeSpan.FromTicks(extraTicks)));
}
