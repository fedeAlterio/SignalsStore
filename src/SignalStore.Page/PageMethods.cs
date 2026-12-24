using Microsoft.AspNetCore.Http;

namespace SignalStore.Page;

internal static class PageMethods
{
    public static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];
}
