using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Persistence.Helpers;

namespace SignalStore.Engine.Tests.Persistence;

public sealed class ValuesPersistencePolicyTests
{
    [Fact]
    public void An_interval_of_half_a_second_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => PersistValuesEveryInterval.Create(TimeSpan.FromMilliseconds(500)));

    [Fact]
    public void An_interval_of_a_day_and_a_second_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => PersistValuesEveryInterval.Create(TimeSpan.FromDays(1).Add(TimeSpan.FromSeconds(1))));

    [Fact]
    public void An_empty_policy_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => default(ValuesPersistencePolicy).RejectInvalidPolicy());
}
