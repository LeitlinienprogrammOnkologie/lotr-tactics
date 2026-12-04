using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// What a faction believes about things of one kind, such as companies, each with its id, in the ordinal order of the ids. It
/// is immutable: learning gives a new one, which shares the ids as long as the faction learns of nothing it didn't know of.
/// </summary>
internal sealed class BeliefsById<T> : IReadOnlyDictionary<string, T>
    where T : class
{
    private readonly string[] _ids;
    private readonly T[] _beliefs;

    private BeliefsById(string[] ids, T[] beliefs)
    {
        _ids = ids;
        _beliefs = beliefs;
    }

    /// <summary>Believing nothing.</summary>
    public static BeliefsById<T> None { get; } = new([], []);

    public int Count => _ids.Length;

    /// <summary>The ids of what the faction believes something about, in ordinal order.</summary>
    public ReadOnlySpan<string> Ids => _ids;

    /// <summary>The beliefs, in the order of <see cref="Ids"/>.</summary>
    public ReadOnlySpan<T> Beliefs => _beliefs;

    public IEnumerable<string> Keys => _ids.AsReadOnly();

    public IEnumerable<T> Values => _beliefs.AsReadOnly();

    public T this[string key] => Find(key) ?? throw new KeyNotFoundException($"There is no belief about '{key}'.");

    /// <summary>The belief about <paramref name="id"/>, or null if there is none.</summary>
    public T? Find(string id) => IndexOf(_ids, _ids.Length, id) is var i and >= 0 ? _beliefs[i] : null;

    public bool ContainsKey(string key) => Find(key) is not null;

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out T value) => (value = Find(key)) is not null;

    /// <summary>These after learning <paramref name="belief"/> about <paramref name="id"/>, in place of what was believed about it.</summary>
    public BeliefsById<T> With(string id, T belief)
    {
        var learning = new Learning(this);
        learning.Set(id, belief);
        return learning.Learned();
    }

    /// <summary>These without what is believed about <paramref name="id"/>.</summary>
    public BeliefsById<T> Without(string id) =>
        IndexOf(_ids, _ids.Length, id) is var i and >= 0
            ? new BeliefsById<T>([.. _ids[..i], .. _ids[(i + 1)..]], [.. _beliefs[..i], .. _beliefs[(i + 1)..]])
            : this;

    public IEnumerator<KeyValuePair<string, T>> GetEnumerator()
    {
        for (int i = 0; i < _ids.Length; i++)
        {
            yield return KeyValuePair.Create(_ids[i], _beliefs[i]);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <returns>Where <paramref name="id"/> is, or if it isn't there, the complement of where it belongs.</returns>
    private static int IndexOf(string[] ids, int count, string id)
    {
        int low = 0;
        int high = count - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2;
            int order = string.CompareOrdinal(ids[middle], id);
            if (order == 0)
            {
                return middle;
            }

            (low, high) = order < 0 ? (middle + 1, high) : (low, middle - 1);
        }

        return ~low;
    }

    /// <summary>Learns several beliefs at once, starting from what was believed <paramref name="before"/>.</summary>
    internal struct Learning(BeliefsById<T> before)
    {
        private string[] _ids = before._ids;
        private T[] _beliefs = before._beliefs;
        private int _count = before._ids.Length;

        /// <summary>Replaces the belief about <paramref name="id"/> with <paramref name="belief"/>, or adds it.</summary>
        /// <returns>The belief it replaced, or null if there was none.</returns>
        public T? Set(string id, T belief)
        {
            if (ReferenceEquals(_beliefs, before._beliefs))
            {
                _beliefs = before._beliefs.AsSpan().ToArray();
            }

            int i = IndexOf(_ids, _count, id);
            if (i >= 0)
            {
                var replaced = _beliefs[i];
                _beliefs[i] = belief;
                return replaced;
            }

            Insert(~i, id, belief);
            return null;
        }

        /// <summary>What is believed after all that.</summary>
        public readonly BeliefsById<T> Learned() =>
            ReferenceEquals(_beliefs, before._beliefs) ? before : new BeliefsById<T>(Exactly(_ids), Exactly(_beliefs));

        private void Insert(int at, string id, T belief)
        {
            if (ReferenceEquals(_ids, before._ids) || _count == _ids.Length)
            {
                Array.Resize(ref _ids, _count + 4);
                Array.Resize(ref _beliefs, _count + 4);
            }

            Array.Copy(_ids, at, _ids, at + 1, _count - at);
            Array.Copy(_beliefs, at, _beliefs, at + 1, _count - at);
            _ids[at] = id;
            _beliefs[at] = belief;
            _count++;
        }

        private readonly TItem[] Exactly<TItem>(TItem[] items) => items.Length == _count ? items : items[.._count];
    }
}
