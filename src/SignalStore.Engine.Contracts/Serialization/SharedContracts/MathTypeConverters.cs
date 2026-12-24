using SignalStore.Contracts.MathTypes;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class Vector3DConverter : ImmutableContractCopier<Vector3D>, IConverter<Vector3D, SerializedVector3D>
{
    public Vector3D ConvertFromSurrogate(in SerializedVector3D surrogate) => new(surrogate.X, surrogate.Y, surrogate.Z);

    public SerializedVector3D ConvertToSurrogate(in Vector3D value) => new(value.X, value.Y, value.Z);
}

[GenerateSerializer]
public readonly record struct SerializedVector3D([property: Id(0)] double X, [property: Id(1)] double Y, [property: Id(2)] double Z);

[RegisterConverter, RegisterCopier]
public sealed class QuaternionConverter : ImmutableContractCopier<Quaternion>, IConverter<Quaternion, SerializedQuaternion>
{
    public Quaternion ConvertFromSurrogate(in SerializedQuaternion surrogate) => new(surrogate.X, surrogate.Y, surrogate.Z, surrogate.W);

    public SerializedQuaternion ConvertToSurrogate(in Quaternion value) => new(value.X, value.Y, value.Z, value.W);
}

[GenerateSerializer]
public readonly record struct SerializedQuaternion([property: Id(0)] double X, [property: Id(1)] double Y, [property: Id(2)] double Z, [property: Id(3)] double W);

[RegisterConverter, RegisterCopier]
public sealed class Matrix3Converter : ImmutableContractCopier<Matrix3>, IConverter<Matrix3, SerializedMatrix3>
{
    public Matrix3 ConvertFromSurrogate(in SerializedMatrix3 surrogate) => new(
        surrogate.M11, surrogate.M12, surrogate.M13,
        surrogate.M21, surrogate.M22, surrogate.M23,
        surrogate.M31, surrogate.M32, surrogate.M33);

    public SerializedMatrix3 ConvertToSurrogate(in Matrix3 value) => new(
        value.M11, value.M12, value.M13,
        value.M21, value.M22, value.M23,
        value.M31, value.M32, value.M33);
}

[GenerateSerializer]
public readonly record struct SerializedMatrix3(
    [property: Id(0)] double M11, [property: Id(1)] double M12, [property: Id(2)] double M13,
    [property: Id(3)] double M21, [property: Id(4)] double M22, [property: Id(5)] double M23,
    [property: Id(6)] double M31, [property: Id(7)] double M32, [property: Id(8)] double M33);

[RegisterConverter, RegisterCopier]
public sealed class Matrix4Converter : ImmutableContractCopier<Matrix4>, IConverter<Matrix4, SerializedMatrix4>
{
    public Matrix4 ConvertFromSurrogate(in SerializedMatrix4 surrogate) => new(
        surrogate.M11, surrogate.M12, surrogate.M13, surrogate.M14,
        surrogate.M21, surrogate.M22, surrogate.M23, surrogate.M24,
        surrogate.M31, surrogate.M32, surrogate.M33, surrogate.M34,
        surrogate.M41, surrogate.M42, surrogate.M43, surrogate.M44);

    public SerializedMatrix4 ConvertToSurrogate(in Matrix4 value) => new(
        value.M11, value.M12, value.M13, value.M14,
        value.M21, value.M22, value.M23, value.M24,
        value.M31, value.M32, value.M33, value.M34,
        value.M41, value.M42, value.M43, value.M44);
}

[GenerateSerializer]
public readonly record struct SerializedMatrix4(
    [property: Id(0)] double M11, [property: Id(1)] double M12, [property: Id(2)] double M13, [property: Id(3)] double M14,
    [property: Id(4)] double M21, [property: Id(5)] double M22, [property: Id(6)] double M23, [property: Id(7)] double M24,
    [property: Id(8)] double M31, [property: Id(9)] double M32, [property: Id(10)] double M33, [property: Id(11)] double M34,
    [property: Id(12)] double M41, [property: Id(13)] double M42, [property: Id(14)] double M43, [property: Id(15)] double M44);
