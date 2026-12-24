namespace SignalStore.Engine.Tools;

public sealed class OperationsOneAfterAnother
{
    Task _lastOperation = Task.CompletedTask;

    public Task Run(Func<Task> operation)
    {
        var running = RunAfter(_lastOperation, operation);
        _lastOperation = running;
        return running;
    }

    static async Task RunAfter(Task previousOperation, Func<Task> operation)
    {
        await TheEndOf(previousOperation);
        await operation();
    }

    static Task TheEndOf(Task operationThatMayFail) => Task.WhenAny(operationThatMayFail);
}
