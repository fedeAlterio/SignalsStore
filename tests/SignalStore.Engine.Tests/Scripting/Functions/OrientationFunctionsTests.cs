using SignalStore.Contracts.MathTypes;
using SignalStore.Engine.Scripting.Functions;

namespace SignalStore.Engine.Tests.Scripting.Functions;

public class OrientationFunctionsTests
{
    const double Tolerance = 0.02;

    static double Degrees(double radians) => radians * 180 / Math.PI;

    [Fact]
    public Task FlatPhoneFacingNorthHasZeroHeading()
    {
        var q = OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 9.81, 0, 30, -40);
        var heading = OrientationFunctions.Heading(q);

        Assert.True(heading < 1 || heading > 359, $"heading was {heading}");

        return Task.CompletedTask;
    }

    [Fact]
    public Task RotatingFlatPhoneChangesHeading()
    {
        var north = OrientationFunctions.Heading(OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 9.81, 0, 30, -40));
        var east = OrientationFunctions.Heading(OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 9.81, -30, 0, -40));
        var west = OrientationFunctions.Heading(OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 9.81, 30, 0, -40));

        Assert.NotEqual(north, east, 1);
        Assert.NotEqual(east, west, 1);
        Assert.InRange(Math.Abs(east - west), 150, 210);

        return Task.CompletedTask;
    }

    [Fact]
    public Task QuaternionIsNormalized()
    {
        var q = OrientationFunctions.FromAccelerometerMagnetometer(1, 2, 9, 5, 30, -40);

        Assert.Equal(1.0, q.Length, 3);

        return Task.CompletedTask;
    }

    [Fact]
    public Task DegenerateInputReturnsIdentity()
    {
        Assert.Equal(Quaternion.Identity, OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 0, 0, 30, -40));
        Assert.Equal(Quaternion.Identity, OrientationFunctions.FromAccelerometerMagnetometer(0, 0, 9.81, 0, 0, -40));

        return Task.CompletedTask;
    }

    [Fact]
    public Task EulerRoundTrips()
    {
        var q = OrientationFunctions.FromEuler(0.3, -0.7, 1.1);
        var euler = OrientationFunctions.ToEuler(q);

        Assert.Equal(0.3, euler.X, 3);
        Assert.Equal(-0.7, euler.Y, 3);
        Assert.Equal(1.1, euler.Z, 3);

        return Task.CompletedTask;
    }

    [Fact]
    public Task AxisAngleRotatesVector()
    {
        var q = OrientationFunctions.FromAxisAngle(new Vector3D(0, 0, 1), Math.PI / 2);
        var rotated = q.Rotate(new Vector3D(1, 0, 0));

        Assert.Equal(0, rotated.X, 3);
        Assert.Equal(1, rotated.Y, 3);
        Assert.Equal(0, rotated.Z, 3);

        return Task.CompletedTask;
    }

    [Fact]
    public Task SlerpReachesBothEnds()
    {
        var from = OrientationFunctions.FromAxisAngle(new Vector3D(0, 0, 1), 0);
        var to = OrientationFunctions.FromAxisAngle(new Vector3D(0, 0, 1), Math.PI / 2);

        var start = OrientationFunctions.Slerp(from, to, 0);
        var end = OrientationFunctions.Slerp(from, to, 1);
        var mid = OrientationFunctions.Slerp(from, to, 0.5);

        Assert.Equal(0, Degrees(OrientationFunctions.ToEuler(start).Z), 1);
        Assert.Equal(90, Degrees(OrientationFunctions.ToEuler(end).Z), 1);
        Assert.Equal(45, Degrees(OrientationFunctions.ToEuler(mid).Z), 1);

        return Task.CompletedTask;
    }

    [Fact]
    public Task AngleHelpersTakeTheShortWay()
    {
        Assert.Equal(2 * Math.PI - 6.0, CalcFunctions.AngleDelta(3.0, -3.0), 3);
        Assert.InRange(CalcFunctions.WrapAngle(3 * Math.PI), -Math.PI - Tolerance, Math.PI + Tolerance);
        Assert.Equal(0, CalcFunctions.Deadzone(0.05, 0.1));
        Assert.Equal(0.5, CalcFunctions.Deadzone(0.5, 0.1));
        Assert.Equal(50, CalcFunctions.MapRange(0.5, 0, 1, 0, 100), 3);

        return Task.CompletedTask;
    }
}
