using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class AsynchronousWorkSharedByKeyTests
{
    readonly AsynchronousWorkSharedByKey<string> _work = new();
    readonly TaskCompletionSource _workMayEnd = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int _runs;

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Callers_of_the_same_key_wait_for_the_work_already_running()
    {
        var first = _work.RunOrJoinTheRunning("orders", CountAndWait, CancellationToken.None);
        var second = _work.RunOrJoinTheRunning("orders", CountAndWait, CancellationToken.None);
        _workMayEnd.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(1, _runs);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Work_that_ended_runs_again_for_the_next_caller()
    {
        _workMayEnd.SetResult();
        await _work.RunOrJoinTheRunning("orders", CountAndWait, CancellationToken.None);
        await _work.RunOrJoinTheRunning("orders", CountAndWait, CancellationToken.None);

        Assert.Equal(2, _runs);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_caller_that_gives_up_does_not_stop_the_work_of_the_others()
    {
        using var givesUp = new CancellationTokenSource();
        var impatient = _work.RunOrJoinTheRunning("orders", CountAndWait, givesUp.Token);
        var patient = _work.RunOrJoinTheRunning("orders", CountAndWait, CancellationToken.None);

        await givesUp.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => impatient);
        _workMayEnd.SetResult();
        await patient;

        Assert.Equal(1, _runs);
    }

    async Task CountAndWait()
    {
        Interlocked.Increment(ref _runs);
        await _workMayEnd.Task;
    }
}
