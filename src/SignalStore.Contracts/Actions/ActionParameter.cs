namespace SignalStore.Contracts.Actions;

public enum ActionParameterType
{
    Integer,
    Float,
    Boolean,
    String,
    Json
}

public sealed record ActionParameter(ActionParameterName Name, ActionParameterType Type);
