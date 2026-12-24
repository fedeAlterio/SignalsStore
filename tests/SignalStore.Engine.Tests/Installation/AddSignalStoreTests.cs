using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Orleans.Configuration;
using Orleans.Storage;
using SignalStore.Engine.DataAccess.OrleansTables;
using SignalStore.Engine.Installation.Helpers;
using SignalStore.Engine.Storage;

namespace SignalStore.Engine.Tests.Installation;

public sealed class AddSignalStoreTests
{
    const string Database = "Host=localhost;Database=signalstore";

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void A_missing_connection_string_is_rejected_before_the_silo_starts(string connectionString)
    {
        using var host = HostWith(silo => silo.UseInMemoryReminderService().AddSignalStore(options => options.PostgresConnectionString = connectionString));

        Assert.Contains("PostgresConnectionString", RejectionOf(host));
    }

    [Fact]
    public void A_silo_without_reminders_is_rejected_before_it_starts()
    {
        using var host = HostWith(static silo => silo.AddSignalStore(static options => options.PostgresConnectionString = Database));

        Assert.Contains("reminder", RejectionOf(host));
    }

    [Fact]
    public void A_complete_configuration_is_accepted()
    {
        using var host = HostWithSignalStore();

        ValidateTheConfigurationOf(host);
    }

    [Fact]
    public void Only_the_storage_of_signalstore_uses_its_serializer()
    {
        using var host = HostWithSignalStore();

        var storage = host.Services.GetRequiredService<IOptionsMonitor<AdoNetGrainStorageOptions>>().Get(SignalStoreGrainStorage.Name);

        Assert.IsType<OrleansGrainStorageSerializer>(storage.GrainStorageSerializer);
        Assert.Equal(Database.WithALimitOfConnectionsUnlessItHasOne(), storage.ConnectionString);
        Assert.IsNotType<OrleansGrainStorageSerializer>(host.Services.GetRequiredService<IGrainStorageSerializer>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_part_of_the_orleans_tables_creates_the_table_that_proves_it_exists()
    {
        foreach (var part in new[] { OrleansTablesPart.Queries, OrleansTablesPart.GrainStorage, OrleansTablesPart.Reminders, OrleansTablesPart.Clustering })
        {
            var script = await part.ReadTheScript(CancellationToken.None);

            Assert.Contains($"CREATE TABLE {part.TableThatProvesItExists}\n", script, StringComparison.OrdinalIgnoreCase);
        }
    }

    static IHost HostWithSignalStore() =>
        HostWith(static silo => silo.UseInMemoryReminderService().AddSignalStore(static options => options.PostgresConnectionString = Database));

    static IHost HostWith(Action<ISiloBuilder> configure)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.UseOrleans(silo => configure(silo.UseLocalhostClustering()));
        return builder.Build();
    }

    static string RejectionOf(IHost host) => Assert.Throws<OrleansConfigurationException>(() => ValidateTheConfigurationOf(host)).Message;

    static void ValidateTheConfigurationOf(IHost host)
    {
        foreach (var validator in host.Services.GetServices<IConfigurationValidator>())
        {
            validator.ValidateConfiguration();
        }
    }
}
