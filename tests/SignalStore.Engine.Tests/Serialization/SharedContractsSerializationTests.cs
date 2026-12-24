using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Tests.Serialization;

public sealed class SharedContractsSerializationTests
{
    static readonly DateTimeOffset Noon = new(2026, 1, 31, 12, 0, 0, TimeSpan.FromHours(1));
    static readonly Vector3D Vector = new(1, 2, 3);
    static readonly Quaternion Rotation = new(1, 2, 3, 4);
    static readonly Matrix3 SmallMatrix = Matrix3.FromRowMajor([1, 2, 3, 4, 5, 6, 7, 8, 9]);
    static readonly Matrix4 LargeMatrix = Matrix4.FromRowMajor([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16]);

    static readonly object[] OneOfEveryConvertedContract =
    [
        VariablePath.ParseOrThrow("kitchen.temperature"),
        ActionName.ParseOrThrow("open"),
        ActionParameterName.ParseOrThrow("room"),
        FunctionName.ParseOrThrow("Average"),
        FunctionParameterName.ParseOrThrow("room"),
        SpaceName.ParseOrThrow("home"),
        new ActionParameter(ActionParameterName.ParseOrThrow("room"), ActionParameterType.String),
        new CumulativeMeasurementUnit(CumulativeUnit.KilowattHour),
        new RateMeasurementUnit(IntegrableRateUnit.Kilowatt),
        new LevelMeasurementUnit(LevelUnit.Celsius),
        new UnspecifiedSemantics(),
        new GaugeSemantics(new LevelMeasurementUnit(LevelUnit.Celsius)),
        new CounterSemantics(CumulativeUnit.KilowattHour),
        new RateSemantics(IntegrableRateUnit.Kilowatt),
        Vector,
        Rotation,
        SmallMatrix,
        LargeMatrix,
        new IntegerValue(7),
        new FloatValue(1.5),
        new RangedFloatValue(2.5),
        new BooleanValue(true),
        new StringValue("warm"),
        new StringUnionValue("open"),
        new ColorValue(1, 2, 3, 4),
        new DateTimeValue(Noon),
        new TimeSpanValue(TimeSpan.FromMinutes(5)),
        JsonValue.Parse("{\"rooms\":3}"),
        new Vector3DValue(Vector),
        new QuaternionValue(Rotation),
        new Matrix3Value(SmallMatrix),
        new Matrix4Value(LargeMatrix),
        new ArrayValue([new IntegerValue(1), new StringValue("two")]),
        new EffectRunsValue(EffectRunHistory.Create(Noon, 3)),
        new CronJobFiringsValue(new LastCronJobFiring(Noon)),
        new NoEffectRunYet(),
        EffectRunHistory.Create(Noon, 3),
        new NoCronJobFiringYet(),
        new LastCronJobFiring(Noon),
        new IntegerType(),
        new FloatType(),
        new BooleanType(),
        new StringType(),
        new ColorType(),
        new Vector3DType(),
        new DateTimeType(),
        new TimeSpanType(),
        new JsonType(),
        new QuaternionType(),
        new Matrix3Type(),
        new Matrix4Type(),
        new EffectRunsType(),
        new CronJobFiringsType(),
        RangedFloatType.Between(1, 9),
        StringUnionType.Create(["open", "closed"]),
        ArrayType.Create(new IntegerType()),
        new ReceivedNumber(1.5),
        new ReceivedText("warm"),
        new ReceivedBoolean(true),
        new ReceivedJsonText("[1]")
    ];

    static readonly Type[] ContractsThatNeverTravelBetweenGrains =
    [
        typeof(ScaleToBaseUnit),
        typeof(ScaleAndOffsetToBaseUnit),
        typeof(RateIntegral),
        typeof(MeasurementUnitDescription),
        typeof(ParsedVariablePath),
        typeof(InvalidVariablePath)
    ];

    readonly IServiceProvider _services = new ServiceCollection().AddSerializer(serializer => serializer.AddUnionSerialization()).BuildServiceProvider();

    [Fact]
    public void Every_shared_contract_survives_a_trip_between_grains()
    {
        var serializer = _services.GetRequiredService<Serializer>();
        Assert.All(OneOfEveryConvertedContract, contract => Assert.Equal(contract, serializer.Deserialize<object>(serializer.SerializeToArray(contract))));
    }

    [Fact]
    public void Immutable_shared_contracts_are_shared_instead_of_copied()
    {
        var copier = _services.GetRequiredService<DeepCopier>();
        var immutableContracts = OneOfEveryConvertedContract.Where(contract => contract is not (ArrayValue or ValueType));
        Assert.All(immutableContracts, contract => Assert.Same(contract, copier.Copy(contract)));
    }

    [Fact]
    public void A_rejection_keeps_its_message_between_grains()
    {
        var serializer = _services.GetRequiredService<Serializer>();
        var received = serializer.Deserialize<Exception>(serializer.SerializeToArray<Exception>(new SignalStoreValidationException("wrong")));
        Assert.Equal("wrong", Assert.IsType<SignalStoreValidationException>(received).Message);
    }

    [Fact]
    public void Every_shared_contract_that_travels_between_grains_has_an_example_here()
    {
        var contracts = typeof(VariablePath).Assembly.GetExportedTypes()
            .Where(type => !type.IsNested && !type.IsEnum && !type.IsUnionType && !(type.IsAbstract && type.IsSealed) && !type.IsSubclassOf(typeof(Exception)));
        Assert.Empty(contracts.Except(ContractsThatNeverTravelBetweenGrains).Except(OneOfEveryConvertedContract.Select(contract => contract.GetType())));
    }
}
