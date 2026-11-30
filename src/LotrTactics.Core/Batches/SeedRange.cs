namespace LotrTactics.Core.Batches;

/// <summary>The <paramref name="Count"/> consecutive seeds from <paramref name="First"/> up.</summary>
/// <exception cref="ArgumentOutOfRangeException">
/// <paramref name="Count"/> is below 1, or the range would go beyond the largest seed.
/// </exception>
public sealed record SeedRange(ulong First, int Count)
{
    public ulong First { get; } = First;

    public int Count { get; } = Checked(First, Count);

    /// <summary>The highest seed in the range.</summary>
    public ulong Last => First + (ulong)(Count - 1);

    /// <summary>The seeds from <see cref="First"/> up, in order.</summary>
    public IEnumerable<ulong> InOrder()
    {
        for (int i = 0; i < Count; i++)
        {
            yield return First + (ulong)i;
        }
    }

    private static int Checked(ulong first, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1, nameof(Count));
        if ((ulong)(count - 1) > ulong.MaxValue - first)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Count), count, $"{count} seeds from {first} up would go beyond the largest seed, {ulong.MaxValue}.");
        }

        return count;
    }
}
