namespace SignalStore.Contracts.MathTypes;

public readonly record struct Quaternion(double X, double Y, double Z, double W)
{
    public static Quaternion Identity { get; } = new(0, 0, 0, 1);

    public double LengthSquared => X * X + Y * Y + Z * Z + W * W;

    public double Length => Math.Sqrt(LengthSquared);

    public Quaternion Normalized()
    {
        var length = Length;
        return length < 1e-12 ? Identity : new Quaternion(X / length, Y / length, Z / length, W / length);
    }

    public Quaternion Conjugated() => new(-X, -Y, -Z, W);

    public static Quaternion operator *(Quaternion a, Quaternion b) => new(
        a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
        a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
        a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

    public Vector3D Rotate(Vector3D v)
    {
        var q = Normalized();
        var t = new Vector3D(
            2 * (q.Y * v.Z - q.Z * v.Y),
            2 * (q.Z * v.X - q.X * v.Z),
            2 * (q.X * v.Y - q.Y * v.X));

        return new Vector3D(
            v.X + q.W * t.X + q.Y * t.Z - q.Z * t.Y,
            v.Y + q.W * t.Y + q.Z * t.X - q.X * t.Z,
            v.Z + q.W * t.Z + q.X * t.Y - q.Y * t.X);
    }
}
