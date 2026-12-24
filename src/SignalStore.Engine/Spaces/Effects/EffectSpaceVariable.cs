using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Effects.Dtos;
using SignalStore.Engine.Spaces.Effects.Helpers;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class EffectSpaceVariable : IDisposable
{
    public EffectSpaceVariable(VariablePath path, EffectVariableDefinition definition, EffectBaseline baseline, PacingDeadline deadline)
    {
        Definition = definition;
        Baseline = baseline;
        Deadline = deadline;
        Paths = definition.PathsAt(path);
        (Script, InputPaths) = ScriptAndInputPathsOf(path, definition, Paths);
    }

    public EffectVariableDefinition Definition { get; }

    public EffectVariablePaths Paths { get; }

    public IReadOnlyList<VariablePath> InputPaths { get; }

    public EffectBaseline Baseline { get; private set; }

    public PacingDeadline Deadline { get; private set; }

    public EffectFailureSinceTheActivation LastFailure { get; private set; } = NoEffectFailureSinceTheActivation.Instance;

    public EvaluationOutcome LastRun => LastFailure.Value is FailedEffectRun failed ? new EvaluationFailed(failed.Error) : EvaluationSucceeded.Instance;

    public EffectScriptOfTheVariable Script { get; }

    public static EffectSpaceVariable RestoredFrom(VariablePath path, SavedEffectVariable saved) => new(path, saved.Definition, saved.Baseline, saved.Deadline);

    public bool IsPendingWith(EffectBaselineDependencyValues dependencyValues) =>
        !(Baseline.Value is EffectBaselineDependencyValues baseline && baseline.Equals(dependencyValues))
        && !(LastFailure.Value is FailedEffectRun failed && failed.DependencyValues.Equals(dependencyValues));

    public bool TryAlignTheBaselineToThePathsCheckedIn(EffectBaselineDependencyValues dependencyValues)
    {
        if (Baseline.Value is not EffectBaselineDependencyValues baseline || baseline.ChecksTheSamePathsAs(dependencyValues))
        {
            return false;
        }

        Baseline = baseline.WithThePathsCheckedIn(dependencyValues);
        return true;
    }

    public void RecordASuccessfulRunWith(EffectBaselineDependencyValues dependencyValues)
    {
        Baseline = dependencyValues;
        LastFailure = NoEffectFailureSinceTheActivation.Instance;
    }

    public void RecordAFailedRunWith(EffectBaselineDependencyValues dependencyValues, string error) =>
        LastFailure = new FailedEffectRun(dependencyValues, error);

    public bool ReplaceTheDeadlineIfItDiffers(PacingDeadline deadline)
    {
        if (Deadline.Equals(deadline))
        {
            return false;
        }

        Deadline = deadline;
        return true;
    }

    public void Dispose()
    {
        if (Script.Value is EffectScriptForItsInputTypes inline)
        {
            inline.Dispose();
        }
    }

    static (EffectScriptOfTheVariable Script, IReadOnlyList<VariablePath> InputPaths) ScriptAndInputPathsOf(VariablePath path, EffectVariableDefinition definition, EffectVariablePaths paths)
    {
        switch (definition.Source.Value)
        {
            case InlineEffectScript inline:
                var inputPaths = paths.InputPathsInSlotOrder();
                return (new EffectScriptForItsInputTypes(inline, inputPaths), inputPaths);
            case EffectFunctionBodyBinding binding:
                var body = new BoundEffectFunctionBody(binding, path);
                return (body, body.NamespaceVariablePaths);
            default:
                throw new ArgumentOutOfRangeException(nameof(definition), definition.Source.Value, "An effect source must hold one of its cases.");
        }
    }
}
