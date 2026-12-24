using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Units.Helpers;

namespace SignalStore.AspNetCore.Units;

public static class ListUnitsEndpoint
{
    public static void MapListUnitsEndpoint(this IEndpointRouteBuilder api) => api.MapGet("units", static (CancellationToken cancellationToken) => SignalStoreJson.Answer(UnitJsonHelpers.EveryUnit));
}
