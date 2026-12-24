using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Packaging;
using SignalStore.Engine.Tests.Partitions;
using SignalStore.Engine.Tests.VariableIndex;

namespace SignalStore.Engine.Tests.Spaces;

public static class SpaceGrainTestKit
{
    public static readonly ComputedScriptCompiler ComputedCompilerSharedByEveryTest = new();
    public static readonly EffectScriptCompiler EffectCompilerSharedByEveryTest = new();
    public static readonly SpaceFunctionCatalogCompiler FunctionCatalogCompilerSharedByEveryTest = new();
    public static readonly ActionScriptCompiler ActionCompilerSharedByEveryTest = new();

    public static readonly DateTimeOffset StartOfTheTest = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    public static FakeTimeProvider AddAFakeClock(this TestKitSilo silo)
    {
        var clock = new FakeTimeProvider(StartOfTheTest);
        silo.AddService<TimeProvider>(clock);
        return clock;
    }

    public static void AddAnEmptySavedSpace(this TestKitSilo silo) =>
        silo.AddASavedSpace(new SpaceGrainState());

    public static void AddASavedSpace(this TestKitSilo silo, SpaceGrainState savedSpace)
    {
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, savedSpace);
        silo.AddTheSharedScriptCompiler();
    }

    public static void AddTheSharedScriptCompiler(this TestKitSilo silo) =>
        silo.AddScriptCompilation(ComputedCompilerSharedByEveryTest, EffectCompilerSharedByEveryTest, new InMemoryScriptPackageStore());

    public static void AddScriptCompilersUsedOnlyByThisSilo(this TestKitSilo silo, IScriptPackageStore packageStore) =>
        silo.AddScriptCompilation(new ComputedScriptCompiler(), new EffectScriptCompiler(), packageStore, new SpaceFunctionCatalogCompiler(), new ActionScriptCompiler());

    public static void AddScriptCompilation(this TestKitSilo silo, ComputedScriptCompiler compiler, EffectScriptCompiler effectCompiler, IScriptPackageStore packageStore) =>
        silo.AddScriptCompilation(compiler, effectCompiler, packageStore, FunctionCatalogCompilerSharedByEveryTest, ActionCompilerSharedByEveryTest);

    public static void AddScriptCompilation(this TestKitSilo silo, ComputedScriptCompiler compiler, EffectScriptCompiler effectCompiler, IScriptPackageStore packageStore, SpaceFunctionCatalogCompiler functionCatalogCompiler, ActionScriptCompiler actionCompiler)
    {
        var storeToleratingFailures = packageStore.ToleratingFailures();
        silo.AddService(new SpaceScriptCompilersAndPackages(
            compiler,
            new ComputedScriptPackages(compiler, storeToleratingFailures, NullLogger<ComputedScriptPackages>.Instance),
            effectCompiler,
            new EffectScriptPackages(effectCompiler, storeToleratingFailures, NullLogger<EffectScriptPackages>.Instance),
            actionCompiler,
            new ActionScriptPackages(actionCompiler, storeToleratingFailures, NullLogger<ActionScriptPackages>.Instance),
            new FunctionCatalogScriptPackages(functionCatalogCompiler, storeToleratingFailures, NullLogger<FunctionCatalogScriptPackages>.Instance),
            storeToleratingFailures));
        silo.AddService(Options.Create(new EffectCreationLimitsOptions()));
        silo.AddService<IVariableIndexStore>(new InMemoryVariableIndex());
        silo.AddService(new SpacePartitionTopology(new InMemorySpacePartitionRegistry(), new SpacePartitionDirectory(silo.GrainFactory)));
    }

    public static ScriptPackageStoreToleratingFailures ToleratingFailures(this IScriptPackageStore packageStore) =>
        new(packageStore, NullLogger<ScriptPackageStoreToleratingFailures>.Instance);

    public static SpaceGrainState SavedSpace(this TestKitSilo silo) =>
        silo.StorageManager.GetStorage<SpaceGrainState>(SpaceGrain.StateName).State;

    public static async Task<SpaceGrain> ReactivateInANewSilo(Guid spaceId, SpaceGrainState savedSpace, TimeSpan clockAdvancedBy = default)
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock().Advance(clockAdvancedBy);
        silo.AddASavedSpace(savedSpace);
        return await silo.CreateGrainAsync<SpaceGrain>(spaceId);
    }

    public static async Task<SpaceGrain> CreateSpaceWith(this TestKitSilo silo, params VariablePath[] paths)
    {
        var space = await silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([.. paths.Select(path => NewFloat(path, 0))], VariableConflictPolicy.Fail);
        return space;
    }

    public static NewVariable NewFloat(VariablePath path, double startValue) =>
        new(path, PlainVariableDefinition.StartingAt(new NumericVariableShape(new FloatType(), UnspecifiedSemantics.Instance), new FloatValue(startValue)), "", []);

    public static NewVariable NewInteger(VariablePath path, int startValue) =>
        new(path, PlainVariableDefinition.StartingAt(new NumericVariableShape(new IntegerType(), UnspecifiedSemantics.Instance), new IntegerValue(startValue)), "", []);

    public static NewVariable NewFloatComputed(VariablePath path, string source, params VariablePath[] dependsOn) =>
        NewComputed(path, new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance), source, dependsOn);

    public static NewVariable NewComputed(VariablePath path, ComputedResultShape resultShape, string source, params VariablePath[] dependsOn) =>
        new(path, new ComputedVariableDefinition(resultShape, InlineComputedScript.Create(source, dependsOn)), "", []);

    public static NewVariable NewString(VariablePath path, string startValue) =>
        new(path, PlainVariableDefinition.StartingAt(new NonNumericVariableShape(new StringType()), new StringValue(startValue)), "", []);

    public static NewVariable NewBoolean(VariablePath path, bool startValue) =>
        new(path, PlainVariableDefinition.StartingAt(new NonNumericVariableShape(new BooleanType()), new BooleanValue(startValue)), "", []);

    public static NewVariable NewEffect(VariablePath path, string source, IReadOnlyList<VariablePath> dependsOn, IReadOnlyList<VariablePath> writes, IReadOnlyList<VariablePath>? reads = null, EffectStart? start = null, EffectPacing? pacing = null) =>
        new(path, EffectVariableDefinition.Create(InlineEffectScript.Create(source, dependsOn, reads ?? [], writes), start ?? ImmediateEffectStart.Instance, pacing ?? UnpacedEffect.Instance), "", []);

    public static NewVariable NewCronJob(VariablePath path, string expression, CronRecovery recovery) =>
        new(path, new CronJobVariableDefinition(CronExpressionText.Parse(expression), recovery), "", []);

    public static async Task<EffectRuns> RunsOf(this SpaceGrain space, VariablePath path) =>
        Assert.IsType<EffectRunsValue>((await space.ValueOf(path)).Value).Runs;

    public static async Task<int> RunCountOf(this SpaceGrain space, VariablePath path) =>
        (await space.RunsOf(path)).Value is EffectRunHistory ran ? ran.RunCount : 0;

    public static async Task<EvaluationOutcome> LastRunOf(this SpaceGrain space, VariablePath path) =>
        Assert.IsType<EffectVariableSnapshot>((await space.SnapshotOf(path)).Kind.Value).LastRun;

    public static async Task<VariableSnapshot> SnapshotOf(this SpaceGrain space, VariablePath path) =>
        Assert.Single(await space.GetVariables([path]));

    public static async Task<EvaluationOutcome> LastEvaluationOf(this SpaceGrain space, VariablePath path) =>
        Assert.IsType<ComputedVariableSnapshot>((await space.SnapshotOf(path)).Kind.Value).LastEvaluation;

    public static ValueTask<WriteValuesResult> WriteNow(this SpaceGrain space, VariablePath path, double value) =>
        space.WriteValues([new ValueWrite(path, new FloatValue(value), MeasuredNow.Instance)]);

    public static ValueTask<WriteValuesResult> WriteTextNow(this SpaceGrain space, VariablePath path, string value) =>
        space.WriteValues([new ValueWrite(path, new StringValue(value), MeasuredNow.Instance)]);

    public static async Task<VariableValue> ValueOf(this SpaceGrain space, VariablePath path) =>
        Assert.Single(await space.GetVariables([path])).Value;
}
