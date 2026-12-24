using SignalStore.Contracts.MathTypes;

namespace SignalStore.Engine.Scripting.Functions;

public static class CalcFunctions
{
    public static double Lerp(double from, double to, double amount) => from + (to - from) * Math.Clamp(amount, 0, 1);

    public static double MapRange(double value, double fromMin, double fromMax, double toMin, double toMax)
    {
        var span = fromMax - fromMin;
        return Math.Abs(span) < 1e-12
            ? toMin
            : toMin + (value - fromMin) / span * (toMax - toMin);
    }

    public static double Deadzone(double value, double threshold) => Math.Abs(value) < threshold ? 0 : value;

    public static double Let(double value, Func<double, double> body) => body(value);

    public const int MaxIterations = 100_000;

    public static double Count(double from, double to, Func<double, bool> predicate)
    {
        var start = Math.Ceiling(from);
        var end = Math.Min(Math.Ceiling(to), start + MaxIterations);
        var count = 0;
        for (var n = start; n < end; n++)
        {
            if (predicate(n))
            {
                count++;
            }
        }

        return count;
    }

    public static double Advance(double from, double limit, Func<double, bool> predicate)
    {
        var start = Math.Ceiling(from);
        var end = start + Math.Min(Math.Max(limit, 0), MaxIterations);
        var n = start;
        while (n < end && predicate(n))
        {
            n++;
        }

        return n;
    }

    public static double Hash(double n)
    {
        var a = PositiveModulo(Math.Floor(n), 1021);
        var b = PositiveModulo(Math.Floor(Math.Floor(n) / 1021), 1021);
        return PositiveModulo(a * 1013 + b * 733 + 71, 1021) / 1021;
    }

    static double PositiveModulo(double value, double modulus) => value - modulus * Math.Floor(value / modulus);

    public static double Degrees(double radians) => radians * 180 / Math.PI;

    public static double Radians(double degrees) => degrees * Math.PI / 180;

    public static double WrapAngle(double radians)
    {
        var wrapped = Math.IEEERemainder(radians, 2 * Math.PI);
        return double.IsNaN(wrapped) ? 0 : wrapped;
    }

    public static double AngleDelta(double from, double to) => WrapAngle(to - from);

    public static double LerpAngle(double from, double to, double amount) => WrapAngle(from + AngleDelta(from, to) * Math.Clamp(amount, 0, 1));

    public static Vector3D Lerp(Vector3D from, Vector3D to, double amount)
    {
        var t = Math.Clamp(amount, 0, 1);
        return new Vector3D(
            from.X + (to.X - from.X) * t,
            from.Y + (to.Y - from.Y) * t,
            from.Z + (to.Z - from.Z) * t);
    }

    public static double Length(Vector3D v) => Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);

    public static Vector3D Normalize(Vector3D v)
    {
        var length = Length(v);
        return length < 1e-9 ? Vector3D.Zero : new Vector3D(v.X / length, v.Y / length, v.Z / length);
    }

    public static double Dot(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    public static Vector3D Cross(Vector3D a, Vector3D b) => new(
        a.Y * b.Z - a.Z * b.Y,
        a.Z * b.X - a.X * b.Z,
        a.X * b.Y - a.Y * b.X);

    public static double Distance(Vector3D a, Vector3D b) => Length(a - b);
}
