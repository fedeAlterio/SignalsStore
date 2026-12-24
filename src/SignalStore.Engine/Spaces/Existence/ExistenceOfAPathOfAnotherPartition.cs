namespace SignalStore.Engine.Spaces.Existence;

public union ExistenceOfAPathOfAnotherPartition(KnownExistence, ExistenceNotKnownYet);

public sealed record KnownExistence(bool Exists)
{
    public static KnownExistence Create(bool exists) => exists ? OfAnExistingPath : OfAMissingPath;

    static KnownExistence OfAnExistingPath { get; } = new(true);

    static KnownExistence OfAMissingPath { get; } = new(false);
}

public sealed record ExistenceNotKnownYet
{
    public static ExistenceNotKnownYet Instance { get; } = new();
}
