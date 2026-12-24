using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Tests.Persistence;

public sealed class SpaceGrainStateSerializationTests
{
    static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    readonly Serializer _serializer = new ServiceCollection()
        .AddSerializer(serializer => serializer.AddUnionSerialization())
        .BuildServiceProvider()
        .GetRequiredService<Serializer>();

    [Fact]
    public void A_space_state_with_a_plain_variable_round_trips()
    {
        var temperature = new SavedVariable(
            VariablePath.ParseOrThrow("home.stove.temperature"),
            new SavedPlainVariable(PlainVariableDefinition.StartingAt(new NumericVariableShape(new FloatType(), new GaugeSemantics(new LevelMeasurementUnit(LevelUnit.Celsius))), new FloatValue(20))),
            VariableMetadata.CreatedNow("Temperature of the stove", ["villa"], Now, CreatedByTheEditor.Instance),
            new FloatValue(83.5),
            Now);
        var original = new SpaceGrainState
        {
            VariablesByPath = new SpaceGrainState().VariablesByPath.Add(temperature.Path, temperature),
            ValuesPersistence = ValuesPersistenceAtAVersion.FirstGiven(new ValuesPersistenceInUse(PersistValuesEveryInterval.Create(TimeSpan.FromMinutes(5)), TheSpaceRoot.Instance))
        };

        var copy = _serializer.Deserialize<SpaceGrainState>(_serializer.SerializeToArray(original));

        Assert.NotNull(copy);
        Assert.Equal(temperature, copy.VariablesByPath[temperature.Path]);
        Assert.Equal(original.ValuesPersistence, copy.ValuesPersistence);
    }
}
