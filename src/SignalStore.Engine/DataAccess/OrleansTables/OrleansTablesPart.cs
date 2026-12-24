namespace SignalStore.Engine.DataAccess.OrleansTables;

public sealed record OrleansTablesPart
{
    OrleansTablesPart(string tableThatProvesItExists, string scriptName)
    {
        TableThatProvesItExists = tableThatProvesItExists;
        ScriptName = scriptName;
    }

    public static OrleansTablesPart Queries { get; } = new("orleansquery", "orleans-queries.sql");
    public static OrleansTablesPart GrainStorage { get; } = new("orleansstorage", "orleans-grain-storage.sql");
    public static OrleansTablesPart Reminders { get; } = new("orleansreminderstable", "orleans-reminders.sql");
    public static OrleansTablesPart Clustering { get; } = new("orleansmembershiptable", "orleans-clustering.sql");

    public string TableThatProvesItExists { get; }
    public string ScriptName { get; }

    public async ValueTask<string> ReadTheScript(CancellationToken cancellationToken)
    {
        await using var script = typeof(OrleansTablesPart).Assembly.GetManifestResourceStream(ScriptName)
            ?? throw new InvalidOperationException($"The script '{ScriptName}' is missing from the assembly.");
        using var reader = new StreamReader(script);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
