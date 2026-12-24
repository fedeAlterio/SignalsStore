using System.Text.Json;
using SignalStore.Client;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

using static SignalStore.Playground.HomePaths.HomeVariablePaths;

namespace SignalStore.Playground.Home;

static class DemoHome
{
    static readonly IReadOnlyList<NewVariableJson> Variables =
    [
        new(Kitchen.Temperature, FloatStartingAt(20), "Temperature measured in the kitchen"),
        new(Kitchen.Target, FloatStartingAt(21), "Temperature wanted in the kitchen"),
        Computed(Kitchen.Difference, new FloatType(), "kitchen.target - kitchen.temperature", "How far the kitchen is from the wanted temperature"),
        new(Kitchen.Display, new PlainDefinitionJson(new StringType()), "Text on the kitchen display"),
        Effect(Kitchen.UpdateTheDisplay, "kitchen.display = $\"{kitchen.temperature} °C\";", [Kitchen.Temperature], "Writes the temperature on the kitchen display"),
        Plain(Kitchen.LastCleaned, new DateTimeType(), "When the kitchen was last cleaned"),
        Plain(Kitchen.ShoppingList, ArrayType.Create(new StringType()), "What to buy"),
        Plain(LivingRoom.Guests, new IntegerType(), "People in the living room"),
        Plain(LivingRoom.IsLightOn, new BooleanType(), "Whether the light is on"),
        Plain(LivingRoom.LightColor, new ColorType(), "Color of the light"),
        Plain(LivingRoom.BlindsOpening, RangedFloatType.Between(0, 100), "How open the blinds are, in percent"),
        Plain(LivingRoom.Mood, StringUnionType.Create(["day", "evening", "night"]), "Mood of the living room"),
        Plain(Laundry.TimeLeft, new TimeSpanType(), "Time left before the laundry is done"),
        Plain(Garden.Forecast, new JsonType(), "Weather forecast"),
        new(Garden.EveryMinute, new CronJobDefinitionJson("* * * * *"), "Fires at every minute"),
        Plain(Robot.Position, new Vector3DType(), "Where the cleaning robot is"),
        Plain(Robot.Orientation, new QuaternionType(), "Where the cleaning robot looks"),
        Plain(Robot.Turn, new Matrix3Type(), "Rotation of the cleaning robot"),
        Plain(Robot.Placement, new Matrix4Type(), "Rotation and position of the cleaning robot")
    ];

    public static async ValueTask PrepareTheDemoHome(this SignalStoreClient client, CancellationToken cancellationToken)
    {
        await client.CreateTheSpaceUnlessItExists(cancellationToken);
        await client.AsSignalStoreSpace(Space).AddVariablesAsync(new NewVariablesJson(Variables, VariableConflictPolicy.Skip), cancellationToken);
    }

    static async ValueTask CreateTheSpaceUnlessItExists(this SignalStoreClient client, CancellationToken cancellationToken)
    {
        var spaces = await client.ListSpacesAsync(cancellationToken);
        if (spaces.All(static space => space.Name != Space))
        {
            await client.CreateSpaceAsync(Space, cancellationToken);
        }
    }

    static NewVariableJson Plain(VariablePath path, VariableValueType type, string description) =>
        new(path, new PlainDefinitionJson(type), description);

    static NewVariableJson Computed(VariablePath path, VariableValueType type, string source, string description) =>
        new(path, new ComputedDefinitionJson(new InlineComputedScriptJson(type, source)), description);

    static NewVariableJson Effect(VariablePath path, string source, IReadOnlyList<VariablePath> dependsOn, string description) =>
        new(path, new EffectDefinitionJson(new InlineEffectScriptJson(source, dependsOn)), description);

    static PlainDefinitionJson FloatStartingAt(double value) => new(new FloatType()) { StartValue = JsonSerializer.SerializeToElement(value) };
}
