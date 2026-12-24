using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Spaces.Model.Abstractions;
using SignalStore.Engine.Spaces.Model.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Model;

[GenerateSignals(EmitModelChanged = false)]
public partial class SpaceVariableSignalModel : IVariableUsedByScripts
{
    readonly ChangeCounterSignal _metadataChanges = new();

    public SpaceVariableSignalModel(VariablePath path, SpaceVariableKind kind, VariableMetadata metadata, VariableValue value, DateTimeOffset valueChangedAt)
    {
        InitializeSignals();
        Path = path;
        Kind = kind;
        Metadata = metadata;
        Value = value;
        ValueChangedAt = valueChangedAt;
    }

    public partial VariableValue Value { get; private set; }

    public partial DateTimeOffset ValueChangedAt { get; private set; }

    [SignalIgnore] public VariablePath Path { get; }

    [SignalIgnore] public SpaceVariableKind Kind { get; }

    [SignalIgnore] public VariableMetadata Metadata { get; private set; }

    [SignalIgnore] public VariableValueType ValueType => Kind.ValueType;

    [SignalIgnore] public DateTimeOffset LastWrittenAtOrTheBeginningOfTime
    {
        get
        {
            var valueChangedAt = ValueChangedAt;
            return valueChangedAt == Metadata.CreatedAt ? DateTimeOffset.MinValue : valueChangedAt;
        }
    }

    public WriteOutcome ChangeValue(VariableValue value, DateTimeOffset valueChangedAt)
    {
        if (Kind.Value is not PlainSpaceVariable)
        {
            return new RejectedWrite($"{Path} is {Kind.KindName} and only its script changes it.");
        }

        if (value.AcceptAs(ValueType).Value is RejectedVariableValue rejected)
        {
            return new RejectedWrite($"{Path}: {rejected.Reason}");
        }

        Value = value;
        ValueChangedAt = valueChangedAt;
        return Written.Instance;
    }

    public void ChangeMetadata(VariableMetadata metadata)
    {
        Metadata = metadata;
        _metadataChanges.TellThatItChanged();
    }

    public void TrackTheMetadata() => _metadataChanges.TrackTheChanges();

    public void ResetToTheStartValue(DateTimeOffset now)
    {
        Value = Kind.StartValue;
        ValueChangedAt = now;
    }

    public bool ReplaceTheValueIfItDiffers(VariableValue value, DateTimeOffset valueChangedAt)
    {
        if (ValueWithoutTrackingIt().Equals(value))
        {
            return false;
        }

        Value = value;
        ValueChangedAt = valueChangedAt;
        return true;
    }

    public void RecordAnEffectRunAt(DateTimeOffset ranAt)
    {
        Value = new EffectRunsValue(ValueWithoutTrackingIt().RunsOfAnEffect().AfterARunAt(ranAt));
        ValueChangedAt = ranAt;
    }

    public VariableValue ValueWithoutTrackingIt() => ValueSignal.UntrackedValue;

    public DateTimeOffset ValueChangedAtWithoutTrackingIt() => ValueChangedAtSignal.UntrackedValue;
}
