using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Where characters are on a tick, as end conditions and anchor preconditions see it.</summary>
internal static class Whereabouts
{
    /// <summary>
    /// Whether <paramref name="character"/> is at <paramref name="place"/> on this tick: their company is there at the
    /// end of it, or arrived there during it, and they act. A subdued character carried somewhere by their captors
    /// hasn't come there themselves.
    /// </summary>
    /// <param name="movements">What the companies did this tick.</param>
    /// <param name="acts">Whether a character acts (<see cref="Characters.StateRules.Acts"/>).</param>
    public static bool IsAt(
        string character, string place, IReadOnlyList<Company> companies, IReadOnlyList<Movement> movements, Func<string, bool> acts) =>
        acts(character)
        && (companies.Any(c => IsAt(c, place) && c.Members.Contains(character, StringComparer.Ordinal))
            || movements.Any(m => m is Arrival && IsAt(m.Company, place) && m.Company.Members.Contains(character, StringComparer.Ordinal)));

    private static bool IsAt(Company company, string place) =>
        company.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal);
}
