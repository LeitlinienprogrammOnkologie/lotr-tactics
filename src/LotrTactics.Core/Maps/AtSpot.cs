using System.Collections;

namespace LotrTactics.Core.Maps;

/// <summary>
/// Those of a list who are at one spot, as <see cref="Spots"/> files them, in the order of the list. Going through them with
/// <c>foreach</c> makes nothing on the heap, as the rules do for every place every day.
/// </summary>
/// <param name="work">Counts each one looked at.</param>
internal readonly struct AtSpot<T>(List<T> all, Spots spots, int spot, WorkCounter work) : IEnumerable<T>
{
    public Enumerator GetEnumerator() => new(all, spots, spots.First(spot), work);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator(List<T> all, Spots spots, int next, WorkCounter work) : IEnumerator<T>
    {
        public T Current { get; private set; } = default!;

        readonly object IEnumerator.Current => Current!;

        public bool MoveNext()
        {
            if (next == Spots.NoOne)
            {
                return false;
            }

            work.LookedAtOne();
            Current = all[next];
            next = spots.After(next);
            return true;
        }

        public readonly void Reset() => throw new NotSupportedException();

        public readonly void Dispose()
        {
        }
    }
}
