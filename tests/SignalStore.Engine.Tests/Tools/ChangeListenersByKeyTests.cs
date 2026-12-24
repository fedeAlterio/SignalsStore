using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class ChangeListenersByKeyTests
{
    readonly ChangeListenersByKey<string> _listeners = new();
    int _heardChanges;

    [Fact]
    public void Only_the_listeners_of_the_changed_key_are_told()
    {
        using var first = _listeners.Listen("room1", HearAChange);
        using var second = _listeners.Listen("room1", HearAChange);
        using var other = _listeners.Listen("room2", HearAChange);

        _listeners.TellThatItChanged("room1");

        Assert.Equal(2, _heardChanges);
    }

    [Fact]
    public void A_key_is_forgotten_when_its_last_listener_leaves()
    {
        var first = _listeners.Listen("room1", HearAChange);
        var second = _listeners.Listen("room1", HearAChange);

        first.Dispose();
        first.Dispose();
        var isKeptForTheSecond = _listeners.HasAny;
        second.Dispose();

        Assert.True(isKeptForTheSecond);
        Assert.False(_listeners.HasAny);
    }

    void HearAChange() => _heardChanges++;
}
