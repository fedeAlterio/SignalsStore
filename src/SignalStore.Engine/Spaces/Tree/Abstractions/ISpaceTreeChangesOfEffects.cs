using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Tree.Abstractions;

public interface ISpaceTreeChangesOfEffects
{
    ValueTask EnsureNamespace(VariablePath path, string description, ValuesPersistenceChoice persistence, CreatedByAnEffect provenance);

    ValueTask EnsureVariable(NewVariable variable, CreatedByAnEffect provenance);

    ValueTask DeleteVariable(VariablePath path);

    ValueTask DeleteNamespace(VariablePath path);
}
