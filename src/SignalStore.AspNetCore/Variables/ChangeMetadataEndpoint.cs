using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Variables;

public static class ChangeMetadataEndpoint
{
    public static void MapChangeMetadataEndpoint(this IEndpointRouteBuilder space) => space.MapPut("variables/metadata", Change);

    static async Task<IResult> Change(SpaceInTheRoute space, JsonBody<VariablesMetadataJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.ChangeMetadata(space.Id, [.. body.Content.Variables.Select(static variable => new VariableMetadataChange(variable.Path, variable.Description, variable.Tags))]);
        return TypedResults.NoContent();
    }
}
