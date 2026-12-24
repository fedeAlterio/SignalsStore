using System.Reflection;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Mcp.Schemas;

namespace SignalStore.AspNetCore.Mcp.Registration;

public static class McpToolsInstaller
{
    static readonly AIJsonSchemaCreateOptions SchemasOfTheArguments = new() { TransformSchemaNode = SchemasOfTheParsedTypes.DescribeTheParsedTypes };

    public static IMcpServerBuilder WithSignalStoreTools<TTools>(this IMcpServerBuilder mcp) where TTools : class
    {
        mcp.Services.AddSingleton<TTools>();
        foreach (var method in typeof(TTools).GetMethods().Where(static method => method.IsDefined(typeof(McpServerToolAttribute))))
        {
            mcp.Services.AddSingleton(services => CreateTheTool<TTools>(method, services));
        }

        return mcp;
    }

    static McpServerTool CreateTheTool<TTools>(MethodInfo method, IServiceProvider services) where TTools : class =>
        McpServerTool.Create(
            method,
            static request => request.Services!.GetRequiredService<TTools>(),
            new McpServerToolCreateOptions
            {
                Services = services,
                SerializerOptions = SignalStoreJson.Options,
                SchemaCreateOptions = SchemasOfTheArguments
            });
}
