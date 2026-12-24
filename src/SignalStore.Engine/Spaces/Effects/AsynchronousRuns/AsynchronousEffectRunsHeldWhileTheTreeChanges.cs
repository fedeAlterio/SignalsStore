namespace SignalStore.Engine.Spaces.Effects.AsynchronousRuns;

public readonly struct AsynchronousEffectRunsHeldWhileTheTreeChanges(EffectRuns runs) : IDisposable
{
    public void Dispose() => runs.StartTheHeldAsynchronousRunsIfTheTreeChangeEnded();
}
