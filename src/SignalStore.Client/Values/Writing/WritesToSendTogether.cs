namespace SignalStore.Client.Values.Writing;

sealed class WritesToSendTogether(ValueWritingOptions options)
{
    readonly List<WriteInProgress> _writes = [];
    int _values;
    int _bytes;

    public IReadOnlyList<WriteInProgress> InSendingOrder => _writes;

    public bool HaveRoomFor(WriteInProgress write) =>
        _writes.Count == 0 || (_values + write.Paths.Count <= options.ValuesToSendTogether && _bytes + write.SizeInBytes <= options.BytesToSendTogether);

    public void Add(WriteInProgress write)
    {
        _writes.Add(write);
        _values += write.Paths.Count;
        _bytes += write.SizeInBytes;
    }

    public void FailWith(Exception failure)
    {
        foreach (var write in _writes)
        {
            write.FailWith(failure);
        }
    }
}
