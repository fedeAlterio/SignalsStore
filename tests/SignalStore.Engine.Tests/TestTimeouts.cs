namespace SignalStore.Engine.Tests;

public static class TestTimeouts
{
    public const int Test = 20_000;
    public static readonly TimeSpan StreamLifetime = TimeSpan.FromSeconds(10);
}
