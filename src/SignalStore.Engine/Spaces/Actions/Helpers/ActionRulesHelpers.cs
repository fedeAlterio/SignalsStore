using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Actions.Helpers;

public static class ActionRulesHelpers
{
    extension(SpaceSignalModel space)
    {
        public void RejectAnActionThatBreaksTheRulesOfTheSpace(ActionDefinition action)
        {
            if (space.RuleTheActionBreaksOrNone(action) is { } brokenRule)
            {
                throw new SignalStoreValidationException(brokenRule);
            }
        }

        public bool AllowsTheAction(ActionDefinition action) => space.RuleTheActionBreaksOrNone(action) is null;

        string? RuleTheActionBreaksOrNone(ActionDefinition action)
        {
            using (Signal.UntrackedScope())
            {
                foreach (var path in action.Reads.Concat(action.Writes))
                {
                    if (space.FindVariable(path) is null)
                    {
                        return $"The action '{action.Name}' uses '{path}', which does not exist on the grain of the space: an action cannot use the variables of a namespace that runs on its own grain.";
                    }
                }

                foreach (var path in action.Writes)
                {
                    if (!space.FindVariable(path)!.IsAPlainVariableThatIsNotAnArray())
                    {
                        return $"The action '{action.Name}' cannot write '{path}': an action writes only plain variables that are not arrays.";
                    }
                }

                return null;
            }
        }
    }

    public static void RejectRemovingAVariableAnActionUses(this IEnumerable<ActionDefinition> actions, IReadOnlyList<VariablePath> removedPaths)
    {
        foreach (var action in actions)
        {
            if (action.Reads.Concat(action.Writes).FirstOrDefault(removedPaths.Contains) is { Text: not null } used)
            {
                throw new SignalStoreValidationException($"'{used}' cannot be removed: the action '{action.Name}' uses it.");
            }
        }
    }

    public static string MessageWhenTheConditionRejects(this ActionDefinition action) => action.Guard.Value switch
    {
        GuardedAction { RejectionMessage.Value: CustomActionRejectionMessage custom } => custom.Text,
        _ => $"The action '{action.Name}' is not allowed now."
    };

    static bool IsAPlainVariableThatIsNotAnArray(this SpaceVariableSignalModel variable) =>
        variable.Kind.Value is PlainSpaceVariable && variable.ValueType.Value is not ArrayType;
}
