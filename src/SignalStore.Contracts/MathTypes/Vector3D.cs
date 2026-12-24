namespace SignalStore.Contracts.MathTypes;

public readonly record struct Vector3D(double X, double Y, double Z)
{
    public static Vector3D operator +(Vector3D a, Vector3D b)
    {
        return new Vector3D(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    }

    public static Vector3D operator -(Vector3D a, Vector3D b)
    {
        return new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    }

    public static Vector3D operator *(double s, Vector3D v)
    {
        return new(s * v.X, s * v.Y, s * v.Z);
    }

    public static Vector3D Zero { get; } = new(0, 0, 0);
    public static Vector3D One { get; } = new(1, 1, 1);
}
