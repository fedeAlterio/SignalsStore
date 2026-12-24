using SignalStore.Engine.Scripting.VariableNames.Helpers;

namespace SignalStore.Engine.Tests.Scripting.VariableNames;

public sealed class NamesInScriptHelpersTests
{
    [Fact]
    public void A_name_tells_where_it_is_written()
    {
        var name = "var one = 1;\nreturn one + kitchen.temperature;".NamesTheScriptDoesNotDeclare().InOrder.Single();

        Assert.Equal((2, 14), (name.Line, name.Column));
    }

    [Theory]
    [InlineData("kitchen.target - kitchen.temperature", "kitchen.target kitchen.temperature")]
    [InlineData("if (a > 0) { return 3; } else if (b > 0) { return 4; } return 5;", "a b")]
    [InlineData("kitchen.count++;", "kitchen.count=")]
    [InlineData("kitchen.total += order.price * 2;", "kitchen.total= order.price")]
    [InlineData("(a, b) = (b, a);", "a= b= b a")]
    [InlineData("var total = 0; total += order.price; return total;", "order.price")]
    [InlineData("return orders.Where(order => order.price > limit).Count();", "orders.Where limit")]
    [InlineData("$\"{kitchen.temperature} °C\"", "kitchen.temperature")]
    [InlineData("room.@float + Variables.Now", "room.float Now")]
    [InlineData("a * b", "a b")]
    [InlineData("room.width * room.height\n\n", "room.width room.height")]
    [InlineData("(room.a) = 3;", "room.a=")]
    [InlineData("nameof(a) + sum(b)", "a b")]
    [InlineData("new Vector3D { X = room.x }", "room.x")]
    [InlineData("DateTimeOffset moment = room.moment; return moment;", "room.moment")]
    [InlineData("a // the rest", "a")]
    [InlineData("return a?.b ?? c;", "a c")]
    [InlineData("/* unfinished", "")]
    public void A_script_tells_the_names_it_does_not_declare(string source, string expected)
    {
        var names = source.NamesTheScriptDoesNotDeclare().InOrder.Select(static name => string.Join('.', name.Segments) + (name.IsAssigned ? "=" : ""));

        Assert.Equal(expected, string.Join(' ', names));
    }
}
