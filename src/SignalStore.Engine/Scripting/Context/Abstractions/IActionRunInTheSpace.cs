namespace SignalStore.Engine.Scripting.Context.Abstractions;

public interface IActionRunInTheSpace
{
    ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar);
}
