using System.Collections;

namespace SignalStore.Engine.Contracts.Tools;

[GenerateSerializer]
public sealed class ValueEqualList<T> : IReadOnlyList<T>, IEquatable<ValueEqualList<T>>
{
    [Id(0)] readonly T[] _items;

    public ValueEqualList(IEnumerable<T> items)
    {
        _items = [.. items];
    }

    public int Count => _items.Length;

    public T this[int index] => _items[index];

    public int IndexOf(T item) => Array.IndexOf(_items, item);

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(ValueEqualList<T>? other) => other is not null && _items.AsSpan().SequenceEqual(other._items, EqualityComparer<T>.Default);

    public override bool Equals(object? other) => Equals(other as ValueEqualList<T>);

    public static bool operator ==(ValueEqualList<T>? left, ValueEqualList<T>? right) => left is null ? right is null : left.Equals(right);

    public static bool operator !=(ValueEqualList<T>? left, ValueEqualList<T>? right) => !(left == right);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var item in _items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}
