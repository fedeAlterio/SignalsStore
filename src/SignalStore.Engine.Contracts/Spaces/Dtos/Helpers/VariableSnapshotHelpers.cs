using SignalStore.Engine.Contracts.Evaluation;

namespace SignalStore.Engine.Contracts.Spaces.Dtos.Helpers;

public static class VariableSnapshotHelpers
{
    extension(VariableSnapshot variable)
    {
        public string? ErrorOfTheLastRun => variable.Kind.Value switch
        {
            ComputedVariableSnapshot { LastEvaluation.Value: EvaluationFailed failed } => failed.Error,
            EffectVariableSnapshot { LastRun.Value: EvaluationFailed failed } => failed.Error,
            _ => null
        };
    }
}
