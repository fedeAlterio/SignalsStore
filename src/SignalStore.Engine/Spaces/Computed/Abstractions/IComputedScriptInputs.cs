namespace SignalStore.Engine.Spaces.Computed.Abstractions;

public interface IComputedScriptInputs : IReadOnlyList<object?>
{
    bool HaveTheInputTypes(IReadOnlyList<Type> inputTypes);

    Type[] ReadTheInputTypes();
}
