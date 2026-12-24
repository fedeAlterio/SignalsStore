using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

public static class TreeChangeOfAnEffectHelpers
{
    extension(TreeChangeOfAnEffect change)
    {
        public VariablePath ChangedPath => change.Value switch
        {
            NamespaceEnsuredByAnEffect ensured => ensured.Path,
            VariableEnsuredByAnEffect ensured => ensured.Variable.Path,
            VariableDeletedByAnEffect deleted => deleted.Path,
            NamespaceDeletedByAnEffect deleted => deleted.Path,
            _ => throw new ArgumentOutOfRangeException(nameof(change), "A tree change of an effect always holds one of its cases.")
        };
    }
}
