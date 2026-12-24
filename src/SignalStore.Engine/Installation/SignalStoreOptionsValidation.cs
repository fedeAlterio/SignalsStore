using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace SignalStore.Engine.Installation;

public sealed class SignalStoreOptionsValidation(IOptions<SignalStoreOptions> options, IServiceProviderIsService registeredServices) : IConfigurationValidator
{
    public void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(options.Value.PostgresConnectionString))
        {
            throw new OrleansConfigurationException($"SignalStore needs a database: set {nameof(SignalStoreOptions)}.{nameof(SignalStoreOptions.PostgresConnectionString)}.");
        }

        if (!registeredServices.IsService(typeof(IReminderTable)))
        {
            throw new OrleansConfigurationException("SignalStore wakes its spaces with Orleans reminders: add a reminder service to the silo.");
        }
    }
}
