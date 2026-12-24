using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Actions;

using static SignalStore.Engine.Tests.Actions.ActionTestKit;

namespace SignalStore.Engine.Tests.Actions;

public sealed class ActionDefinitionTests
{
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    static readonly VariablePath State = VariablePath.ParseOrThrow("orders.o1.state");

    [Fact]
    public void An_action_needs_a_variable_it_writes()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => NewAction("conferma", "var x = 1;", []));

        Assert.Equal("An action needs at least one variable it writes.", rejection.Message);
    }

    [Fact]
    public void A_path_both_read_and_written_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => NewAction("conferma", "orders.o1.state = \"x\";", [State], reads: [State]));

        Assert.Equal("'orders.o1.state' is both read and written: list it only among the writes, which the action can read too.", rejection.Message);
    }

    [Fact]
    public void Repeated_parameter_names_are_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => NewAction(
            "conferma", "orders.o1.quantita = quantita;", [Quantity],
            parameters: [Parameter("quantita", ActionParameterType.Float), Parameter("quantita", ActionParameterType.Integer)]));

        Assert.Equal("The parameter 'quantita' appears more than once.", rejection.Message);
    }

    [Fact]
    public void A_parameter_named_as_the_root_of_a_path_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => NewAction(
            "conferma", "orders.o1.quantita = 1;", [Quantity], parameters: [Parameter("orders", ActionParameterType.Float)]));

        Assert.Equal("The parameter 'orders' has the name of the root of 'orders.o1.quantita': rename one of them.", rejection.Message);
    }

    [Fact]
    public void An_action_has_at_most_twenty_parameters()
    {
        var parameters = Enumerable.Range(0, ActionDefinition.MaximumParameters + 1).Select(index => Parameter($"p{index}", ActionParameterType.Float)).ToList();

        var rejection = Assert.Throws<SignalStoreValidationException>(() => NewAction("conferma", "orders.o1.quantita = 1;", [Quantity], parameters: parameters));

        Assert.Equal("An action can have at most 20 parameters, received 21.", rejection.Message);
    }

    [Fact]
    public void A_rejection_message_longer_than_the_limit_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => GuardedAction.Create("true", new string('x', CustomActionRejectionMessage.MaximumLength + 1)));

        Assert.Equal("A rejection message can hold at most 500 characters, received 501.", rejection.Message);
    }

    [Fact]
    public void An_empty_custom_rejection_message_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => GuardedAction.Create("true", ""));

        Assert.Equal("A custom rejection message cannot be empty: leave it out to answer with the default message.", rejection.Message);
    }
}
