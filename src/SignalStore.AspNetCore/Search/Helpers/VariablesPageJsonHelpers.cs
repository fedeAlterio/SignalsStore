using SignalStore.AspNetCore.Search.Dtos;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.AspNetCore.Search.Helpers;

public static class VariablesPageJsonHelpers
{
    public static VariablesPageJson ToJson(this VariablesPage page) => new(page.Total, page.Variables.ToVariablesJson().Variables, page.Namespaces.ToJson());
}
