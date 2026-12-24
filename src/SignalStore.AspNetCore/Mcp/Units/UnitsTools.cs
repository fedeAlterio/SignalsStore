using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Units.Helpers;
using SignalStore.HttpContracts.Units.Dtos;

namespace SignalStore.AspNetCore.Mcp.Units;

public sealed class UnitsTools
{
    [McpServerTool(Name = "list_units", ReadOnly = true)]
    [Description("Lists the unit codes a numeric variable can have, with their dimension and the semantics that take them (gauge, counter, rate).")]
    public UnitsJson ListUnits() => UnitJsonHelpers.EveryUnit;
}
