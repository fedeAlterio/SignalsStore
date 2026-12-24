using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions;

namespace SignalStore.Engine.Tests.Serialization;

public union SampleUnion(SampleCaseWithText, SampleCaseWithNumber);

[GenerateSerializer]
public sealed record SampleCaseWithText([property: Id(0)] string Text);

[GenerateSerializer]
public sealed record SampleCaseWithNumber([property: Id(0)] int Number);

public enum SampleShift { Morning, Night }

public union SampleUnionWithAnEnumCase(SampleShift, SampleCaseWithText);

[GenerateSerializer]
public sealed record SampleStateHoldingAUnion([property: Id(0)] SampleUnion Choice);

public sealed class UnionSerializationTests
{
    readonly ServiceProvider _services = new ServiceCollection().AddSerializer(serializer => serializer.AddUnionSerialization()).BuildServiceProvider();

    Serializer Serializer => _services.GetRequiredService<Serializer>();

    DeepCopier Copier => _services.GetRequiredService<DeepCopier>();

    [Fact]
    public void A_union_of_records_round_trips_through_the_orleans_serializer()
    {
        SampleUnion original = new SampleCaseWithNumber(42);

        var copy = Serializer.Deserialize<SampleUnion>(Serializer.SerializeToArray(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void A_union_inside_a_state_record_round_trips_through_the_orleans_serializer()
    {
        var original = new SampleStateHoldingAUnion(new SampleCaseWithText("home"));

        var copy = Serializer.Deserialize<SampleStateHoldingAUnion>(Serializer.SerializeToArray(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void An_empty_union_round_trips_as_an_empty_union()
    {
        var copy = Serializer.Deserialize<SampleUnion>(Serializer.SerializeToArray(default(SampleUnion)));

        Assert.Null(copy.Value);
    }

    [Fact]
    public void A_deep_copy_of_a_union_holds_an_equal_case()
    {
        SampleUnion original = new SampleCaseWithText("parcel-7");

        var copy = Copier.Copy(original);

        Assert.Equal(original, copy);
    }

    [Fact]
    public void A_variable_value_holding_an_array_of_unions_round_trips()
    {
        VariableValue original = new ArrayValue([new FloatValue(21.5), ColorValue.FromHex("#ff8000"), JsonValue.Parse("{\"parcel\":7}")]);

        var copy = Serializer.Deserialize<VariableValue>(Serializer.SerializeToArray(original));

        Assert.Equal(original, copy);
    }

    [Fact]
    public void A_union_with_an_enum_case_is_refused_with_the_case_named()
    {
        SampleUnionWithAnEnumCase original = SampleShift.Night;

        var refusal = Assert.ThrowsAny<Exception>(() => Serializer.SerializeToArray(original));

        Assert.Contains("SampleShift", refusal.ToString());
    }
}
