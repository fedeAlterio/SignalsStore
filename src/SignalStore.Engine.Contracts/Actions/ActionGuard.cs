using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Contracts.Actions;

public union ActionGuard(UnguardedAction, GuardedAction);

[GenerateSerializer]
public sealed record UnguardedAction
{
    public static UnguardedAction Instance { get; } = new();
}

[GenerateSerializer]
public sealed record GuardedAction
{
    GuardedAction(string condition, ActionRejectionMessage rejectionMessage)
    {
        Condition = condition;
        RejectionMessage = rejectionMessage;
    }

    [Id(0)] public string Condition { get; }

    [Id(1)] public ActionRejectionMessage RejectionMessage { get; }

    public static GuardedAction Create(string condition) =>
        new(RejectAnInvalidCondition(condition), DefaultActionRejectionMessage.Instance);

    public static GuardedAction Create(string condition, string customRejectionMessage) =>
        new(RejectAnInvalidCondition(condition), CustomActionRejectionMessage.Create(customRejectionMessage));

    static string RejectAnInvalidCondition(string condition)
    {
        ScriptSourceRules.RejectAnEmptyOrTooLongSource(condition, "An action condition");
        return condition;
    }
}
