using SignalStore.Engine.Tools;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Scripting.Context;

public readonly struct Instant
{
    readonly DateTimeOffset _value;
    readonly EarliestDueInstant _due;

    internal Instant(DateTimeOffset value, EarliestDueInstant due)
    {
        _value = value;
        _due = due;
    }

    public static bool operator >=(Instant now, DateTimeOffset at) => now._due.Reached(now._value, at);
    public static bool operator <=(Instant now, DateTimeOffset at) => !now._due.Reached(now._value, at.PlusSaturating(TimeSpan.FromTicks(1)));
    public static bool operator >(Instant now, DateTimeOffset at) => now._due.Reached(now._value, at.PlusSaturating(TimeSpan.FromTicks(1)));
    public static bool operator <(Instant now, DateTimeOffset at) => !now._due.Reached(now._value, at);
    public static bool operator <=(DateTimeOffset at, Instant now) => now >= at;
    public static bool operator >=(DateTimeOffset at, Instant now) => now <= at;
    public static bool operator <(DateTimeOffset at, Instant now) => now > at;
    public static bool operator >(DateTimeOffset at, Instant now) => now < at;
    public static Elapsed operator -(Instant now, DateTimeOffset since) => new(now._value, since, now._due);

    public override string ToString() => "now";
    public override int GetHashCode() => 0;
    public override bool Equals(object? obj) => obj is Instant;
}
