using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Characters;

/// <summary>
/// The members of a company who act (<see cref="StateRules.Acts"/>): the ones who search, hide, fall upon others and
/// hold captives. A subdued character travelling with the company is not one of them.
/// </summary>
internal static class ActingMembers
{
    /// <summary>The members of <paramref name="company"/> who act, in its order.</summary>
    /// <param name="acts">Whether a character acts.</param>
    public static IEnumerable<Character> Of(Company company, Scenario scenario, Func<string, bool> acts) =>
        company.Members.Where(acts).Select(scenario.Character);

    /// <summary>The best <paramref name="rating"/> among the members of <paramref name="company"/> who act.</summary>
    /// <param name="acts">Whether a character acts.</param>
    /// <exception cref="InvalidOperationException">No member of the company acts.</exception>
    public static int Best(Company company, Scenario scenario, Func<string, bool> acts, Func<Ratings, int> rating) =>
        Of(company, scenario, acts).Max(c => rating(c.Ratings));
}
