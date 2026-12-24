using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Tests.Definitions;

public sealed class ComputedVariableDefinitionTests
{
    static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");

    static readonly ComputableNonNumericType[] ComputableNonNumericTypes =
    [
        new BooleanType(), new StringType(), new ColorType(), new Vector3DType(), new DateTimeType(),
        new TimeSpanType(), new JsonType(), new QuaternionType(), new Matrix3Type(), new Matrix4Type()
    ];

    readonly Serializer _serializer = new ServiceCollection()
        .AddSerializer(serializer => serializer.AddUnionSerialization())
        .BuildServiceProvider()
        .GetRequiredService<Serializer>();

    [Fact]
    public void Every_computable_type_has_a_start_value_of_its_own_type()
    {
        ComputedResultShape[] shapes =
        [
            new NumericComputedResultShape(new IntegerType(), UnspecifiedSemantics.Instance),
            new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance),
            .. ComputableNonNumericTypes.Select(type => (ComputedResultShape)new NonNumericComputedResultShape(type))
        ];

        Assert.All(shapes, shape => Assert.IsType<AcceptedVariableValue>(shape.StartValue.AcceptAs(shape.ValueType).Value));
    }

    [Fact]
    public void An_empty_source_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => InlineComputedScript.Create("  ", [Temperature]));

    [Fact]
    public void A_source_longer_than_the_limit_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => InlineComputedScript.Create(new string('x', InlineComputedScript.MaximumSourceLength + 1), []));

    [Fact]
    public void Repeated_dependencies_are_rejected() =>
        Assert.Contains("more than once", Assert.Throws<SignalStoreValidationException>(() => InlineComputedScript.Create("return 1;", [Temperature, Temperature])).Message);

    [Fact]
    public void Two_scripts_with_the_same_source_and_dependencies_are_equal() =>
        Assert.Equal(InlineComputedScript.Create("return 1;", [Temperature]), InlineComputedScript.Create("return 1;", [VariablePath.ParseOrThrow("home.stove.temperature")]));

    [Fact]
    public void A_saved_computed_with_its_time_slots_survives_the_orleans_round_trip()
    {
        var computed = new ComputedVariableDefinition(
            new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance),
            InlineComputedScript.Create("return home.stove.temperature * 2;", [Temperature]));
        var original = new SavedVariable(
            VariablePath.ParseOrThrow("home.stove.doubled"),
            new SavedComputedVariable(computed, [new SavedTemporalSlot("acceso", new BooleanValue(true), new BooleanValue(false), Now)]),
            VariableMetadata.CreatedNow("", [], Now, CreatedByTheEditor.Instance),
            new FloatValue(167),
            Now);

        var copy = _serializer.Deserialize<SavedVariable>(_serializer.SerializeToArray(original));

        Assert.NotNull(copy);
        Assert.Equal(original.Kind, copy.Kind);
    }
}
