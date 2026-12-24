using SignalStore.Contracts.MathTypes;

namespace SignalStore.Engine.Scripting.Functions;

public static class OrientationFunctions
{
    public static Vector3D DeviceTilt(double ax, double ay, double az)
    {
        var g = Normalize(new Vector3D(ax, ay, az));
        if (g is not { } up)
        {
            return Vector3D.Zero;
        }

        var pitch = Math.Atan2(up.Z, up.Y);
        var roll = Math.Atan2(-up.X, Math.Sqrt(up.Y * up.Y + up.Z * up.Z));

        return new Vector3D(-pitch, 0, -roll);
    }

    public static Vector3D SmoothTilt(Vector3D previous, double ax, double ay, double az, double smoothing)
    {
        var target = DeviceTilt(ax, ay, az);
        var amount = Math.Clamp(smoothing, 0, 1);

        return new Vector3D(
            LerpAngle(previous.X, target.X, amount),
            LerpAngle(previous.Y, target.Y, amount),
            LerpAngle(previous.Z, target.Z, amount));
    }

    public static Vector3D SmoothTilt(Vector3D previous, double ax, double ay, double az, double smoothing, double deadzoneDegrees)
    {
        var target = DeviceTilt(ax, ay, az);
        var threshold = Math.Abs(deadzoneDegrees) * Math.PI / 180;
        var amount = Math.Clamp(smoothing, 0, 1);

        return new Vector3D(
            Settle(previous.X, target.X, amount, threshold),
            Settle(previous.Y, target.Y, amount, threshold),
            Settle(previous.Z, target.Z, amount, threshold));
    }

    static double Settle(double from, double to, double amount, double threshold)
    {
        var delta = WrapAngle(to - from);
        return Math.Abs(delta) < threshold ? from : WrapAngle(from + delta * amount);
    }

    static double LerpAngle(double from, double to, double amount) => WrapAngle(from + WrapAngle(to - from) * amount);

    static double WrapAngle(double radians)
    {
        var wrapped = Math.IEEERemainder(radians, 2 * Math.PI);
        return double.IsNaN(wrapped) ? 0 : wrapped;
    }

    public static Quaternion FromAccelerometerMagnetometer(double ax, double ay, double az, double mx, double my, double mz)
    {
        var down = Normalize(new Vector3D(ax, ay, az));
        if (down is not { } d)
        {
            return Quaternion.Identity;
        }

        var east = Normalize(Cross(new Vector3D(mx, my, mz), d));
        if (east is not { } e)
        {
            return Quaternion.Identity;
        }

        var north = Cross(d, e);

        return FromBasis(e, north, d);
    }

    public static Quaternion FromAxisAngle(Vector3D axis, double radians)
    {
        var normalized = Normalize(axis);
        if (normalized is not { } a)
        {
            return Quaternion.Identity;
        }

        var half = radians / 2;
        var sin = Math.Sin(half);

        return new Quaternion(a.X * sin, a.Y * sin, a.Z * sin, Math.Cos(half));
    }

    public static Quaternion FromEuler(double pitch, double yaw, double roll)
    {
        var (sp, cp) = Math.SinCos(pitch / 2);
        var (sy, cy) = Math.SinCos(yaw / 2);
        var (sr, cr) = Math.SinCos(roll / 2);

        return new Quaternion(
            sp * cy * cr + cp * sy * sr,
            cp * sy * cr - sp * cy * sr,
            cp * cy * sr - sp * sy * cr,
            cp * cy * cr + sp * sy * sr);
    }

    public static Vector3D ToEuler(Quaternion q)
    {
        var n = q.Normalized();

        var sinPitch = 2 * (n.W * n.X - n.Y * n.Z);
        var pitch = Math.Abs(sinPitch) >= 1
            ? Math.CopySign(Math.PI / 2, sinPitch)
            : Math.Asin(sinPitch);

        var yaw = Math.Atan2(2 * (n.W * n.Y + n.Z * n.X), 1 - 2 * (n.X * n.X + n.Y * n.Y));
        var roll = Math.Atan2(2 * (n.W * n.Z + n.X * n.Y), 1 - 2 * (n.X * n.X + n.Z * n.Z));

        return new Vector3D(pitch, yaw, roll);
    }

    public static Vector3D ToSceneEuler(Quaternion q)
    {
        var n = q.Normalized();

        var m20 = 2 * (n.X * n.Z - n.W * n.Y);
        var pitch = Math.Asin(Math.Clamp(-m20, -1, 1));

        var roll = Math.Atan2(2 * (n.Y * n.Z + n.W * n.X), 1 - 2 * (n.X * n.X + n.Y * n.Y));
        var yaw = Math.Atan2(2 * (n.X * n.Y + n.W * n.Z), 1 - 2 * (n.Y * n.Y + n.Z * n.Z));

        return new Vector3D(roll, pitch, yaw);
    }

    public static Vector3D DeviceToScene(Quaternion q, double yawOffsetRadians)
    {
        var euler = ToSceneEuler(q);
        return new Vector3D(euler.X, euler.Y, euler.Z + yawOffsetRadians);
    }

    public static Vector3D DeviceToSceneFlat(Quaternion q)
    {
        var euler = ToSceneEuler(q);
        return new Vector3D(euler.X - Math.PI / 2, euler.Y, 0);
    }

    public static Vector3D DeviceToSceneYUp(Quaternion q)
    {
        var euler = ToSceneEuler(q);
        return new Vector3D(euler.X - Math.PI / 2, euler.Y, euler.Z);
    }

    public static double SceneYaw(Quaternion q) => ToSceneEuler(q).Z;

    public static double Heading(Quaternion q)
    {
        var yaw = ToEuler(q).Z;
        var degrees = yaw * 180 / Math.PI;

        return degrees < 0 ? degrees + 360 : degrees;
    }

    public static Quaternion Slerp(Quaternion from, Quaternion to, double amount)
    {
        var a = from.Normalized();
        var b = to.Normalized();
        var t = Math.Clamp(amount, 0, 1);

        var dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;
        if (dot < 0)
        {
            b = new Quaternion(-b.X, -b.Y, -b.Z, -b.W);
            dot = -dot;
        }

        if (dot > 0.9995)
        {
            return new Quaternion(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t).Normalized();
        }

        var theta = Math.Acos(Math.Clamp(dot, -1, 1));
        var sinTheta = Math.Sin(theta);
        var wa = Math.Sin((1 - t) * theta) / sinTheta;
        var wb = Math.Sin(t * theta) / sinTheta;

        return new Quaternion(
            a.X * wa + b.X * wb,
            a.Y * wa + b.Y * wb,
            a.Z * wa + b.Z * wb,
            a.W * wa + b.W * wb).Normalized();
    }

    static Quaternion FromBasis(Vector3D x, Vector3D y, Vector3D z)
    {
        var trace = x.X + y.Y + z.Z;

        if (trace > 0)
        {
            var s = Math.Sqrt(trace + 1) * 2;
            return new Quaternion((y.Z - z.Y) / s, (z.X - x.Z) / s, (x.Y - y.X) / s, 0.25 * s);
        }

        if (x.X > y.Y && x.X > z.Z)
        {
            var s = Math.Sqrt(1 + x.X - y.Y - z.Z) * 2;
            return new Quaternion(0.25 * s, (y.X + x.Y) / s, (z.X + x.Z) / s, (y.Z - z.Y) / s);
        }

        if (y.Y > z.Z)
        {
            var s = Math.Sqrt(1 + y.Y - x.X - z.Z) * 2;
            return new Quaternion((y.X + x.Y) / s, 0.25 * s, (z.Y + y.Z) / s, (z.X - x.Z) / s);
        }

        var t = Math.Sqrt(1 + z.Z - x.X - y.Y) * 2;
        return new Quaternion((z.X + x.Z) / t, (z.Y + y.Z) / t, 0.25 * t, (x.Y - y.X) / t);
    }

    static Vector3D Cross(Vector3D a, Vector3D b) => new(
        a.Y * b.Z - a.Z * b.Y,
        a.Z * b.X - a.X * b.Z,
        a.X * b.Y - a.Y * b.X);

    static Vector3D? Normalize(Vector3D v)
    {
        var length = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return length < 1e-9 ? null : new Vector3D(v.X / length, v.Y / length, v.Z / length);
    }
}
