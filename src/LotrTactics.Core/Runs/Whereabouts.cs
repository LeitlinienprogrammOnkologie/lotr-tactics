using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Where characters are during a tick, as anchor preconditions and end conditions see it.</summary>
internal static class Whereabouts
{
    /// <summary>
    /// Whether <paramref name="character"/> is at <paramref name="place"/> now: their company stands there, and they act.
    /// A subdued character carried somewhere by their captors hasn't come there themselves, and a company that passed
    /// through the place earlier in the day is no longer at it.
    /// </summary>
    /// <param name="acts">Whether a character acts (<see cref="StateRules.Acts"/>).</param>
    public static bool IsAt(string character, string place, IReadOnlyList<Company> companies, Func<string, bool> acts) =>
        acts(character) && companies.CompanyOf(character) is { } company && IsAt(company, place);

    /// <summary>
    /// Whether <paramref name="character"/> has reached <paramref name="place"/> on this tick: they are at it now
    /// (<see cref="IsAt(string, string, IReadOnlyList{Company}, Func{string, bool})"/>), or their company came to it
    /// during the tick and travelled on.
    /// </summary>
    /// <param name="movements">What the companies did this tick.</param>
    /// <param name="acts">Whether a character acts (<see cref="StateRules.Acts"/>).</param>
    public static bool HasReached(
        string character, string place, IReadOnlyList<Company> companies, IReadOnlyList<Movement> movements, Func<string, bool> acts) =>
        IsAt(character, place, companies, acts)
        || (acts(character) && movements.Any(m => m is Arrival && IsAt(m.Company, place) && m.Company.Has(character)));

    private static bool IsAt(Company company, string place) =>
        company.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal);
}
