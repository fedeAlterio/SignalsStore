using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Extensions.Skills;
using SignalStore.AspNetCore.Access;
using SignalStore.AspNetCore.Mcp.Actions;
using SignalStore.AspNetCore.Mcp.Functions;
using SignalStore.AspNetCore.Mcp.Guides;
using SignalStore.AspNetCore.Mcp.Registration;
using SignalStore.AspNetCore.Mcp.Spaces;
using SignalStore.AspNetCore.Mcp.Tree;
using SignalStore.AspNetCore.Mcp.Units;
using SignalStore.AspNetCore.Mcp.Variables;

namespace SignalStore.AspNetCore.Mcp;

public static class SignalStoreMcpInstaller
{
    public static IServiceCollection AddSignalStoreMcp(this IServiceCollection services, ApiAccess access)
    {
        services
            .AddTheApiAccess(access)
            .AddSingleton<VariablesDefinedByAnAgent>()
            .AddMcpServer()
            .WithHttpTransport(static transport => transport.Stateless = true)
            .WithErrorsExplainedToTheAgent()
            .WithNullArgumentsLeftOut()
            .WithSignalStoreTools<SpacesTools>()
            .WithSignalStoreTools<UnitsTools>()
            .WithSignalStoreTools<ReadVariablesTools>()
            .WithSignalStoreTools<DefineVariablesTools>()
            .WithSignalStoreTools<ChangeVariablesTools>()
            .WithSignalStoreTools<TreeTools>()
            .WithSignalStoreTools<ActionsTools>()
            .WithSignalStoreTools<FunctionsTools>()
            .WithSignalStoreTools<GuidesTools>()
            .WithSkillPackages(AgentGuide.EveryGuide.Select(static guide => guide.ToSkill()));
        return services;
    }

    public static IEndpointConventionBuilder MapSignalStoreMcp(this IEndpointRouteBuilder endpoints, string prefix = "/mcp")
    {
        var mcp = endpoints.MapMcp(prefix);
        mcp.RequireTheAccessToken(endpoints.ServiceProvider);
        return mcp;
    }
}
