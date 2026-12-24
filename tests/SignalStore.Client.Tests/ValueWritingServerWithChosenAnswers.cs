using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.Client.Tests;

public sealed class ValueWritingServerWithChosenAnswers : IAsyncDisposable
{
    readonly WebApplication _application;
    readonly StreamsAndTheirAnswers _streams;

    ValueWritingServerWithChosenAnswers(WebApplication application, StreamsAndTheirAnswers streams)
    {
        _application = application;
        _streams = streams;
    }

    public int OpenedStreams => _streams.Opened;

    public static async Task<ValueWritingServerWithChosenAnswers> StartAnswering(Func<int, WriteBatch, Task<WriteReply>> answerOfAStreamToABatch)
    {
        var streams = new StreamsAndTheirAnswers(answerOfAStreamToABatch);
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(streams).AddGrpc();
        var application = builder.Build();
        application.MapGrpcService<Service>();
        await application.StartAsync();
        return new ValueWritingServerWithChosenAnswers(application, streams);
    }

    public HttpMessageHandler CreateHandler() => _application.GetTestServer().CreateHandler();

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    sealed class StreamsAndTheirAnswers(Func<int, WriteBatch, Task<WriteReply>> answer)
    {
        int _opened;

        public int Opened => _opened;

        public int NumberOfANewStream() => Interlocked.Increment(ref _opened);

        public Task<WriteReply> AnswerTo(int stream, WriteBatch batch) => answer(stream, batch);
    }

    sealed class Service(StreamsAndTheirAnswers streams) : ValueWriting.ValueWritingBase
    {
        public override async Task WriteValues(IAsyncStreamReader<WriteRequest> requestStream, IServerStreamWriter<WriteReply> responseStream, ServerCallContext context)
        {
            var stream = streams.NumberOfANewStream();
            await foreach (var request in requestStream.ReadAllAsync(context.CancellationToken))
            {
                if (request.ContentCase == WriteRequest.ContentOneofCase.WriteBatch)
                {
                    await responseStream.WriteAsync(await streams.AnswerTo(stream, request.WriteBatch));
                }
            }
        }
    }
}
