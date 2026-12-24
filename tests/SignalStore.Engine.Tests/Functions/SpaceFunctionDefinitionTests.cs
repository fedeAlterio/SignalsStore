using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Serialization.Unions;

namespace SignalStore.Engine.Tests.Functions;

public sealed class SpaceFunctionDefinitionTests
{
    static readonly VariableValueType Float = new FloatType();
    static readonly VariableValueType Text = new StringType();

    [Fact]
    public void A_function_keeps_its_parameters_in_declaration_order()
    {
        var function = ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("scala"), Parameters(Required("value", Float), Optional("factor", Float, new FloatValue(2))), Float, [], "ComputedBody.Create(() => value * factor)");

        Assert.Equal(["value", "factor"], function.Parameters.Select(static parameter => parameter.Name.Text));
        Assert.Equal(1, function.Parameters.RequiredCount);
    }

    [Fact]
    public void A_scalar_function_cannot_give_a_default_to_its_parameters()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow("scala"), Parameters(Optional("factor", Float, new FloatValue(2))), Float, "factor"));

        Assert.Equal("Only a function that returns a computed or effect body can give a default to its parameters: scripts call the other functions with every argument.", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1scala")]
    [InlineData("sca-la")]
    [InlineData("context")]
    public void An_invalid_function_name_is_rejected(string name)
    {
        Assert.Throws<SignalStoreValidationException>(() => FunctionName.ParseOrThrow(name));
    }

    [Fact]
    public void A_function_name_longer_than_the_limit_is_rejected()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => FunctionName.ParseOrThrow(new string('a', FunctionName.MaximumLength + 1)));

        Assert.Contains($"at most {FunctionName.MaximumLength}", exception.Message);
    }

    [Fact]
    public void A_parameter_with_a_default_before_one_without_is_rejected()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => Parameters(Optional("factor", Float, new FloatValue(2)), Required("value", Float)));

        Assert.Equal("'value' has no default after 'factor', which has one: defaults go only on the last parameters.", exception.Message);
    }

    [Fact]
    public void A_default_of_another_type_than_its_parameter_is_rejected()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => Parameters(Optional("factor", Float, new StringValue("due"))));

        Assert.Equal("The default of 'factor': Expected a Float value, received a String value.", exception.Message);
    }

    [Fact]
    public void A_repeated_parameter_is_rejected()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => Parameters(Required("value", Float), Required("value", Text)));

        Assert.Equal("The parameter 'value' is declared more than once.", exception.Message);
    }

    [Fact]
    public void More_parameters_than_the_limit_are_rejected()
    {
        var tooMany = Enumerable.Range(0, FunctionParameters.MaximumCount + 1).Select(index => Required($"p{index}", Float)).ToArray();

        var exception = Assert.Throws<SignalStoreValidationException>(() => Parameters(tooMany));

        Assert.Equal($"A function takes at most {FunctionParameters.MaximumCount} parameters, received {FunctionParameters.MaximumCount + 1}.", exception.Message);
    }

    [Fact]
    public void A_parameter_name_that_starts_with_an_uppercase_letter_is_rejected()
    {
        Assert.Throws<SignalStoreValidationException>(() => FunctionParameterName.ParseOrThrow("Value"));
    }

    [Fact]
    public void An_empty_or_too_long_body_is_rejected()
    {
        Assert.Throws<SignalStoreValidationException>(() => ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow("vuota"), Parameters(), Float, " "));
        var exception = Assert.Throws<SignalStoreValidationException>(() => ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow("lunga"), Parameters(), Float, new string('1', SpaceFunctionLimits.MaximumBodyLength + 1)));

        Assert.Equal($"A function body can hold at most {SpaceFunctionLimits.MaximumBodyLength} characters, received {SpaceFunctionLimits.MaximumBodyLength + 1}.", exception.Message);
    }

    [Fact]
    public void A_function_cannot_return_the_runs_of_an_effect()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow("esecuzioni"), Parameters(), EffectRunsType.Instance, "0"));

        Assert.Equal("A function cannot take or return the runs of an effect.", exception.Message);
    }

    [Fact]
    public void A_namespace_variable_declared_twice_or_inside_another_is_rejected()
    {
        var twice = Assert.Throws<SignalStoreValidationException>(() => ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("total"), Parameters(), Float, [Variable("price", Float), Variable("price", Float)], "ComputedBody.Create(() => 0)"));
        var inside = Assert.Throws<SignalStoreValidationException>(() => ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("total"), Parameters(), Float, [Variable("riga", Text), Variable("riga.price", Float)], "ComputedBody.Create(() => 0)"));

        Assert.Equal("The namespace variable 'price' is declared more than once.", twice.Message);
        Assert.Equal("The namespace variable 'riga.price' is inside the namespace variable 'riga'.", inside.Message);
    }

    [Fact]
    public void A_namespace_variable_named_like_a_parameter_is_rejected()
    {
        var exception = Assert.Throws<SignalStoreValidationException>(() => ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("total"), Parameters(Required("price", Float)), Float, [Variable("price", Float)], "ComputedBody.Create(() => 0)"));

        Assert.Equal("The namespace variable 'price' has the name of a parameter.", exception.Message);
    }

    [Fact]
    public void More_namespace_variables_than_the_limit_are_rejected()
    {
        var tooMany = Enumerable.Range(0, SpaceFunctionLimits.MaximumNamespaceVariables + 1).Select(index => Variable($"v{index}", Float)).ToArray();

        var exception = Assert.Throws<SignalStoreValidationException>(() => ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("total"), Parameters(), Float, tooMany, "ComputedBody.Create(() => 0)"));

        Assert.Equal($"A function body can declare at most {SpaceFunctionLimits.MaximumNamespaceVariables} namespace variables, received {SpaceFunctionLimits.MaximumNamespaceVariables + 1}.", exception.Message);
    }

    [Fact]
    public void An_effect_body_needs_a_variable_that_triggers_it_and_one_it_writes()
    {
        var withoutTrigger = Assert.Throws<SignalStoreValidationException>(() => EffectBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("label"), Parameters(), [Role("label", Text, EffectNamespaceVariableRole.Write)], "EffectBody.Create(async () => { })"));
        var withoutWrite = Assert.Throws<SignalStoreValidationException>(() => EffectBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("label"), Parameters(), [Role("state", Text, EffectNamespaceVariableRole.Trigger)], "EffectBody.Create(async () => { })"));

        Assert.Equal("An effect body needs at least one namespace variable with the role Trigger or TriggerAndWrite.", withoutTrigger.Message);
        Assert.Equal("An effect body needs at least one namespace variable with the role Write or TriggerAndWrite.", withoutWrite.Message);
    }

    [Fact]
    public void Every_kind_of_function_round_trips_through_the_orleans_serializer()
    {
        var serializer = new ServiceCollection().AddSerializer(builder => builder.AddUnionSerialization()).BuildServiceProvider().GetRequiredService<Serializer>();
        SpaceFunctionDefinition[] functions =
        [
            ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow("scala"), Parameters(Required("value", Float), Required("factor", Float)), Float, "value * factor"),
            ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("scalata"), Parameters(Optional("factor", Float, new FloatValue(2))), Float, [], "ComputedBody.Create(() => factor)"),
            ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("total"), Parameters(), Float, [Variable("price", Float)], "ComputedBody.Create(() => Platform.This.Variables.price)"),
            EffectBodyFunctionDefinition.Create(FunctionName.ParseOrThrow("label"), Parameters(Required("pantry", Text)), [Role("state", Text, EffectNamespaceVariableRole.Trigger), Role("label", Text, EffectNamespaceVariableRole.Write)], "EffectBody.Create(async () => { Platform.This.Variables.label = pantry; })")
        ];

        foreach (var function in functions)
        {
            Assert.Equal(function, serializer.Deserialize<SpaceFunctionDefinition>(serializer.SerializeToArray(function)));
        }
    }

    static FunctionParameters Parameters(params FunctionParameter[] parameters) => FunctionParameters.Create(parameters);

    static FunctionParameter Required(string name, VariableValueType type) => new(FunctionParameterName.ParseOrThrow(name), type, NoDefaultArgument.Instance);

    static FunctionParameter Optional(string name, VariableValueType type, VariableValue defaultValue) => new(FunctionParameterName.ParseOrThrow(name), type, new DefaultArgument(defaultValue));

    static FunctionNamespaceVariable Variable(string relativePath, VariableValueType type) => new(VariablePath.ParseOrThrow(relativePath), type);

    static EffectFunctionNamespaceVariable Role(string relativePath, VariableValueType type, EffectNamespaceVariableRole role) => new(VariablePath.ParseOrThrow(relativePath), type, role);
}
