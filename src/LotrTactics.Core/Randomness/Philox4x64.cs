namespace LotrTactics.Core.Randomness;

/// <summary>Four 64-bit words: a Philox counter or an output block.</summary>
public readonly record struct Philox4x64Block(ulong X0, ulong X1, ulong X2, ulong X3);

/// <summary>Two 64-bit key words.</summary>
public readonly record struct PhiloxKey(ulong K0, ulong K1);

/// <summary>
/// Philox4x64-10, the counter-based generator of Salmon, Moraes, Dror and Shaw (2011),
/// as published in Random123. A pure function of counter and key: no state, no order dependence.
/// Copied from new-tellus (ADR-0004).
/// </summary>
public static class Philox4x64
{
    public const int Rounds = 10;

    private const ulong M0 = 0xD2E7470EE14C6C93UL;
    private const ulong M1 = 0xCA5A826395121157UL;
    private const ulong W0 = 0x9E3779B97F4A7C15UL; // golden ratio
    private const ulong W1 = 0xBB67AE8584CAA73BUL; // sqrt(3) - 1

    public static Philox4x64Block Generate(Philox4x64Block counter, PhiloxKey key)
    {
        unchecked
        {
            ulong c0 = counter.X0, c1 = counter.X1, c2 = counter.X2, c3 = counter.X3;
            ulong k0 = key.K0, k1 = key.K1;
            for (int round = 0; round < Rounds; round++)
            {
                if (round > 0)
                {
                    k0 += W0;
                    k1 += W1;
                }

                ulong hi0 = Math.BigMul(M0, c0, out ulong lo0);
                ulong hi1 = Math.BigMul(M1, c2, out ulong lo1);
                ulong n0 = hi1 ^ c1 ^ k0;
                ulong n2 = hi0 ^ c3 ^ k1;
                c0 = n0;
                c1 = lo1;
                c2 = n2;
                c3 = lo0;
            }

            return new Philox4x64Block(c0, c1, c2, c3);
        }
    }
}
