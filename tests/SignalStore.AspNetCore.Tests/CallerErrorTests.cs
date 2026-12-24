using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orleans.Runtime;
using Orleans.Serialization;
using SignalStore.AspNetCore.Errors.Helpers;

namespace SignalStore.AspNetCore.Tests;

public sealed class CallerErrorTests
{
    const string DetailsOfTheCluster = "Unable to connect to S10.0.0.7:11111:157111172";

    [Fact]
    public void A_server_that_stopped_before_answering_asks_the_caller_to_try_again_without_describing_the_cluster()
    {
        var failure = new SiloUnavailableException(DetailsOfTheCluster);

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, failure.StatusCodeForTheCallerOrNull());
        Assert.Contains("Try again", failure.MessageForTheCaller());
        Assert.DoesNotContain(DetailsOfTheCluster, failure.MessageForTheCaller());
    }

    [Fact]
    public void A_database_that_cannot_be_reached_asks_the_caller_to_try_again()
    {
        var failure = new InvalidOperationException("A query failed.", new NpgsqlException(DetailsOfTheCluster, new TimeoutException()));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, failure.StatusCodeForTheCallerOrNull());
        Assert.Contains("Try again", failure.MessageForTheCaller());
        Assert.DoesNotContain(DetailsOfTheCluster, failure.MessageForTheCaller());
    }

    [Theory]
    [InlineData(PostgresErrorCodes.CannotConnectNow, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(PostgresErrorCodes.AdminShutdown, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(PostgresErrorCodes.TooManyConnections, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(PostgresErrorCodes.DeadlockDetected, null)]
    public void A_refusal_of_the_database_is_understood_the_same_after_a_grain_call(string sqlState, int? expectedStatusCode)
    {
        var refusal = new InvalidOperationException("A save failed.", new PostgresException(DetailsOfTheCluster, "FATAL", "FATAL", sqlState));

        Assert.Equal(expectedStatusCode, refusal.StatusCodeForTheCallerOrNull());
        Assert.Equal(expectedStatusCode, AfterAGrainCall(refusal).StatusCodeForTheCallerOrNull());
    }

    [Fact]
    public void A_request_that_needs_too_much_memory_names_the_script_as_the_probable_cause()
    {
        var failure = new OutOfMemoryException();

        Assert.Equal(StatusCodes.Status500InternalServerError, failure.StatusCodeForTheCallerOrNull());
        Assert.Contains("A script", failure.MessageForTheCaller());
    }

    static Exception AfterAGrainCall(Exception exception)
    {
        using var services = new ServiceCollection()
            .AddSerializer()
            .Configure<ExceptionSerializationOptions>(static exceptions => exceptions.SupportedNamespacePrefixes.Add("Npgsql"))
            .BuildServiceProvider();
        var serializer = services.GetRequiredService<Serializer>();
        return serializer.Deserialize<Exception>(serializer.SerializeToArray(exception))!;
    }
}
