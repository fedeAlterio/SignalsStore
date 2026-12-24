using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SignalStore.Engine.DataAccess;

public sealed class SignalStoreDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SignalStoreDbContext>
{
    public SignalStoreDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SignalStoreDbContext>().UseNpgsql("Host=localhost;Database=signalstore").Options);
}
