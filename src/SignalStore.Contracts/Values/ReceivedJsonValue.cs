namespace SignalStore.Contracts.Values;

public union ReceivedJsonValue(ReceivedNumber, ReceivedText, ReceivedBoolean, ReceivedJsonText);

public sealed record ReceivedNumber(double Number);

public sealed record ReceivedText(string Text);

public sealed record ReceivedBoolean(bool IsTrue);

public sealed record ReceivedJsonText(string Json);
