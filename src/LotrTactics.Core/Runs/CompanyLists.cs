using LotrTactics.Core.Characters;

namespace LotrTactics.Core.Runs;

/// <summary>Finding a company among companies someone reads, such as a run's. The run's own rules find them in its <see cref="CompanyList"/>.</summary>
internal static class CompanyLists
{
    /// <summary>
    /// The index of the company <paramref name="character"/> is in, or -1 if they are in none: only the killed are in none.
    /// </summary>
    public static int IndexOfCompanyOf(this IReadOnlyList<Company> companies, string character)
    {
        for (int i = 0; i < companies.Count; i++)
        {
            if (companies[i].Has(character))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The company <paramref name="character"/> is in, or null if they are in none: only the killed are in none.</summary>
    public static Company? CompanyOf(this IReadOnlyList<Company> companies, string character) =>
        companies.IndexOfCompanyOf(character) is var i and >= 0 ? companies[i] : null;
}
