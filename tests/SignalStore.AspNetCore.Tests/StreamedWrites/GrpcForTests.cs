using Grpc.Core;
using Grpc.Net.Client;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.Tests.StreamedWrites;

public static class GrpcForTests
{
    public static OpenWriteStream OpenAWriteStream(this HttpMessageHandler server, string? authorization = null)
    {
        var channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions { HttpHandler = server, DisposeHttpClient = true });
        var headers = authorization is null ? new Metadata() : new Metadata { { "Authorization", authorization } };
        return new OpenWriteStream(new ValueWriting.ValueWritingClient(channel).WriteValues(headers));
    }

    public static async Task<OpenWriteStream> OpenAWriteStreamOn(this HttpMessageHandler server, string space)
    {
        var stream = server.OpenAWriteStream();
        await stream.OpenTheSpace(space);
        return stream;
    }

    public static ValueWrite Number(uint variable, double number) => new() { VariableNumber = variable, Number = number };

    public static ValueWrite Boolean(uint variable, bool value) => new() { VariableNumber = variable, Boolean = value };

    public static ValueWrite Text(uint variable, string text) => new() { VariableNumber = variable, Text = text };

    public static ValueWrite JsonText(uint variable, string json) => new() { VariableNumber = variable, Json = json };
}
