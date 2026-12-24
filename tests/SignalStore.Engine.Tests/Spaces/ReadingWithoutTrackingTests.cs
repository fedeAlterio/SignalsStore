using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class ReadingWithoutTrackingTests
{
    static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Reading_a_variable_without_tracking_it_inside_a_computation_allocates_nothing()
    {
        var variable = KitchenTemperature();
        long bytesOfTheValue = -1, bytesOfTheChangeTime = -1;

        using var computation = new Effect(() =>
        {
            bytesOfTheValue = BytesAllocatedBy(variable.ValueWithoutTrackingIt);
            bytesOfTheChangeTime = BytesAllocatedBy(variable.ValueChangedAtWithoutTrackingIt);
        }, EffectKind.Computation);

        Assert.Equal(0, bytesOfTheValue);
        Assert.Equal(0, bytesOfTheChangeTime);
    }

    [Fact]
    public void Reading_a_variable_without_tracking_it_does_not_run_the_computation_again()
    {
        var variable = KitchenTemperature();
        var runs = 0;
        using var computation = new Effect(() =>
        {
            runs++;
            _ = variable.ValueWithoutTrackingIt();
            _ = variable.ValueChangedAtWithoutTrackingIt();
        }, EffectKind.Computation);

        variable.ChangeValue(new FloatValue(21), Now.AddSeconds(1));

        Assert.Equal(1, runs);
        Assert.Equal(new FloatValue(21), variable.ValueWithoutTrackingIt());
        Assert.Equal(Now.AddSeconds(1), variable.ValueChangedAtWithoutTrackingIt());
    }

    [Fact]
    public void Comparing_two_evaluation_outcomes_allocates_nothing()
    {
        EvaluationOutcome succeeded = EvaluationSucceeded.Instance;
        EvaluationOutcome failed = new EvaluationFailed("wrong");
        EvaluationOutcome failedInTheSameWay = new EvaluationFailed("wrong");

        Assert.Equal(failed, failedInTheSameWay);
        Assert.NotEqual(succeeded, failed);
        Assert.Equal(0, BytesAllocatedBy(() => EqualityComparer<EvaluationOutcome>.Default.Equals(succeeded, succeeded)));
    }

    static SpaceVariableSignalModel KitchenTemperature() => new(
        VariablePath.ParseOrThrow("kitchen.temperature"),
        new PlainSpaceVariable(PlainVariableDefinition.StartingAt(new NumericVariableShape(new FloatType(), UnspecifiedSemantics.Instance), new FloatValue(20))),
        VariableMetadata.CreatedNow("", [], Now, CreatedByTheEditor.Instance),
        new FloatValue(20),
        Now);

    static long BytesAllocatedBy<TResult>(Func<TResult> action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
