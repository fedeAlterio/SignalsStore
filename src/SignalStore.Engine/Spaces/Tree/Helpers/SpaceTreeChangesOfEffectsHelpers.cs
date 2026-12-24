using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.CronJobs;
using SignalStore.Engine.Spaces.Effects;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Tree.Helpers;

public static class SpaceTreeChangesOfEffectsHelpers
{
    extension(SpaceVariableSignalModel variable)
    {
        public bool IsAlreadyDefinedAs(VariableDefinition definition) => definition.Value switch
        {
            PlainVariableDefinition plain => variable.Kind.Value is PlainSpaceVariable existing && existing.Definition.Shape.Equals(plain.Shape),
            ComputedVariableDefinition computed => variable.Kind.Value is ComputedSpaceVariable existing && existing.Definition.Equals(computed),
            EffectVariableDefinition effect => variable.Kind.Value is EffectSpaceVariable existing && existing.Definition.Equals(effect),
            CronJobVariableDefinition cronJob => variable.Kind.Value is CronJobSpaceVariable existing && existing.Definition.Equals(cronJob),
            _ => false
        };

        public void RejectAChangeByAnEffectOfAnElementOfTheEditor()
        {
            if (variable.Metadata.Provenance.Value is CreatedByTheEditor)
            {
                throw new SignalStoreValidationException($"'{variable.Path}' was created in the editor: an effect cannot change it.");
            }
        }
    }

    extension(SpaceSignalModel space)
    {
        public void RejectDeletingANamespaceAsAVariable(VariablePath path)
        {
            if (space.IsANamespace(path))
            {
                throw new SignalStoreValidationException($"'{path}' is a namespace: delete it with {nameof(EffectPlatform.DeleteNamespaceAsync)}.");
            }
        }

        public void RejectDeletingAVariableAsANamespace(VariablePath path)
        {
            if (space.HasVariable(path))
            {
                throw new SignalStoreValidationException($"'{path}' is a variable: delete it with {nameof(EffectPlatform.DeleteAsync)}.");
            }
        }

        public void RejectDeletingANamespaceThatHoldsAnElementOfTheEditor(VariablePath path)
        {
            var namespaceOfTheEditor = space.NamespacesAtOrBelowAnyOf([path]).FirstOrDefault(below => space.NamespacesByPath[below].Provenance.Value is CreatedByTheEditor);
            var variableOfTheEditor = space.VariablesAtOrBelowAnyOf([path]).FirstOrDefault(below => space.FindVariable(below)!.Metadata.Provenance.Value is CreatedByTheEditor);
            if ((namespaceOfTheEditor.Text ?? variableOfTheEditor.Text) is { } elementOfTheEditor)
            {
                throw new SignalStoreValidationException($"'{path}' holds '{elementOfTheEditor}', created in the editor: an effect cannot delete it.");
            }
        }
    }
}
