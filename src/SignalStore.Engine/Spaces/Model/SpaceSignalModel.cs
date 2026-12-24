using System.Collections.Immutable;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;
using SignalStore.Engine.Spaces.Existence.Dtos;
using SignalStore.Engine.Spaces.Model.Abstractions;
using SignalStore.Engine.Spaces.Model.Helpers;
using SignalStore.Engine.Spaces.Replicas;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Model;

[GenerateSignals]
public partial class SpaceSignalModel
{
    readonly Dictionary<VariablePath, Signal<bool>> _existenceOfTheCheckedPaths = [];
    readonly ChangeListenersByKey<TreeParent> _listenersOfTheChildren = new();

    public event Action<VariablePath>? NamespaceChanged;

    public partial int StructureVersion { get; private set; }

    [SignalIgnore] public DictionarySignal<VariablePath, SpaceVariableSignalModel> VariablesByPath { get; } = new();

    [SignalIgnore] public DictionarySignal<VariablePath, VariableReplicaSignalModel> ReplicasByPath { get; } = new();

    [SignalIgnore] public DictionarySignal<VariablePath, ReplicatedExistence> ExistenceReplicasByPath { get; } = new();

    [SignalIgnore] public ImmutableDictionary<VariablePath, NamespaceDefinition> NamespacesByPath { get; private set; } = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty;

    [SignalIgnore] public int NumberOfLiveElementsCreatedByEffects { get; private set; }

    public bool HasVariable(VariablePath path) => VariablesByPath.ContainsKey(path);

    public bool IsANamespace(VariablePath path) => NamespacesByPath.ContainsKey(path);

    public bool HoldsAVariableOrANamespaceAt(VariablePath path)
    {
        using (Signal.UntrackedScope())
        {
            return HasVariable(path) || IsANamespace(path);
        }
    }

    public bool ExistenceOfTheCheckedPath(VariablePath path)
    {
        if (!_existenceOfTheCheckedPaths.TryGetValue(path, out var existence))
        {
            existence = new Signal<bool>(HoldsAVariableOrANamespaceAt(path));
            _existenceOfTheCheckedPaths[path] = existence;
        }

        return existence.Value;
    }

    public bool HasListenersOfTheChildren() => _listenersOfTheChildren.HasAny;

    public IDisposable ListenToTheChildrenOf(TreeParent parent, Action whenTheyChange) => _listenersOfTheChildren.Listen(parent, whenTheyChange);

    public void TellThatTheChildrenChanged(TreeParent parent) => _listenersOfTheChildren.TellThatItChanged(parent);

    public SpaceVariableSignalModel? FindVariable(VariablePath path) => VariablesByPath.TryGetValue(path, out var variable) ? variable : null;

    public VariableReplicaSignalModel? FindReplica(VariablePath path) => ReplicasByPath.TryGetValue(path, out var replica) ? replica : null;

    public IVariableUsedByScripts? FindVariableUsedByScripts(VariablePath path) =>
        FindVariable(path) ?? (IVariableUsedByScripts?)(FindReplica(path) is { IsOfAnExistingVariable: true } replica ? replica : null);

    public void AddOrReplaceReplica(VariableReplicaSignalModel replica) => ReplicasByPath[replica.Path] = replica;

    public void RemoveReplica(VariablePath path) => ReplicasByPath.Remove(path);

    public void AddOrReplaceVariable(SpaceVariableSignalModel variable)
    {
        NumberOfLiveElementsCreatedByEffects += variable.Metadata.Provenance.OneIfCreatedByAnEffect() - VariableCreatedByAnEffectAt(variable.Path);
        VariablesByPath[variable.Path] = variable;
        StructureVersion++;
        TellWhoFollowsTheStructureAt(variable.Path);
    }

    public void RemoveVariable(VariablePath path)
    {
        var removedCreatedByAnEffect = VariableCreatedByAnEffectAt(path);
        if (VariablesByPath.Remove(path))
        {
            NumberOfLiveElementsCreatedByEffects -= removedCreatedByAnEffect;
            StructureVersion++;
            TellWhoFollowsTheStructureAt(path);
        }
    }

    public void AddOrReplaceNamespace(NamespaceDefinition definition)
    {
        NumberOfLiveElementsCreatedByEffects += definition.Provenance.OneIfCreatedByAnEffect() - (NamespacesByPath.TryGetValue(definition.Path, out var replaced) ? replaced.Provenance.OneIfCreatedByAnEffect() : 0);
        NamespacesByPath = NamespacesByPath.SetItem(definition.Path, definition);
        StructureVersion++;
        TellWhoFollowsTheStructureAt(definition.Path);
        NamespaceChanged?.Invoke(definition.Path);
    }

    public void RemoveNamespace(VariablePath path)
    {
        if (NamespacesByPath.TryGetValue(path, out var removed))
        {
            NumberOfLiveElementsCreatedByEffects -= removed.Provenance.OneIfCreatedByAnEffect();
            NamespacesByPath = NamespacesByPath.Remove(path);
            StructureVersion++;
            TellWhoFollowsTheStructureAt(path);
            TellThatTheChildrenChanged(new TheNamespaceAt(path));
            NamespaceChanged?.Invoke(path);
        }
    }

    int VariableCreatedByAnEffectAt(VariablePath path)
    {
        using (Signal.UntrackedScope())
        {
            return FindVariable(path)?.Metadata.Provenance.OneIfCreatedByAnEffect() ?? 0;
        }
    }

    void TellWhoFollowsTheStructureAt(VariablePath path)
    {
        TellThatTheChildrenChanged(path.TreeParent);
        if (_existenceOfTheCheckedPaths.TryGetValue(path, out var existence))
        {
            existence.Value = HoldsAVariableOrANamespaceAt(path);
        }
    }
}
