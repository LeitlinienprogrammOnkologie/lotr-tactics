using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Changes to who travels with whom, keeping every character who is not killed in exactly one company. A company that
/// loses its last member is removed from the list.
/// </summary>
internal static class CompanyChanges
{
    /// <summary>Moves <paramref name="character"/> into the company <paramref name="companyOf"/> is in, as its last member.</summary>
    public static void Join(List<Company> companies, string character, string companyOf)
    {
        int from = IndexOf(companies, character);
        int to = IndexOf(companies, companyOf);
        if (from == to)
        {
            return;
        }

        companies[to] = companies[to] with { Members = [.. companies[to].Members, character] };
        Remove(companies, from, character);
    }

    /// <summary>
    /// Takes <paramref name="character"/> out of their company into a company of one where it stands, named
    /// <paramref name="name"/> and added at the end of the list. Its id is the character's id, or if a company already
    /// has that, the character's id followed by "-2", "-3" and so on. A character who is already alone stays as they are.
    /// </summary>
    public static void Leave(List<Company> companies, string character, string name)
    {
        int from = IndexOf(companies, character);
        var company = companies[from];
        if (company.Members.Count == 1)
        {
            return;
        }

        Remove(companies, from, character);
        companies.Add(new Company(FreeId(companies, character), name, [character], company.Position));
    }

    /// <summary>Moves <paramref name="character"/> into the company with the id <paramref name="company"/>, as its last member.</summary>
    public static void JoinCompanyWithId(List<Company> companies, string character, string company)
    {
        int from = IndexOf(companies, character);
        int to = companies.FindIndex(c => string.Equals(c.Id, company, StringComparison.Ordinal));
        if (to < 0)
        {
            throw new InvalidOperationException($"There is no company '{company}'.");
        }

        if (from == to)
        {
            return;
        }

        companies[to] = companies[to] with { Members = [.. companies[to].Members, character] };
        Remove(companies, from, character);
    }

    /// <summary>
    /// Takes <paramref name="character"/> out of their company into a new company of one where it stands, named
    /// <paramref name="name"/> and added at the end of the list, with an id as in <see cref="Leave"/>. Unlike
    /// <see cref="Leave"/>, a character who is alone also moves to a new company, so they never keep the name of a company
    /// they were only held in.
    /// </summary>
    public static void SetApart(List<Company> companies, string character, string name)
    {
        int from = IndexOf(companies, character);
        var position = companies[from].Position;
        Remove(companies, from, character);
        companies.Add(new Company(FreeId(companies, character), name, [character], position));
    }

    /// <summary>Takes <paramref name="character"/> out of their company and out of every company, as the killed are.</summary>
    public static void Drop(List<Company> companies, string character) => Remove(companies, IndexOf(companies, character), character);

    /// <summary>
    /// Puts <paramref name="character"/> at <paramref name="place"/>. If they travel with others, they first leave
    /// their company as in <see cref="Leave"/>, under <paramref name="name"/>.
    /// </summary>
    public static void Move(List<Company> companies, string character, string name, string place)
    {
        Leave(companies, character, name);
        int index = IndexOf(companies, character);
        companies[index] = companies[index] with { Position = new AtPlace(place) };
    }

    private static string FreeId(List<Company> companies, string character)
    {
        string id = character;
        for (int n = 2; companies.Exists(c => string.Equals(c.Id, id, StringComparison.Ordinal)); n++)
        {
            id = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{character}-{n}");
        }

        return id;
    }

    private static void Remove(List<Company> companies, int index, string character)
    {
        var company = companies[index];
        if (company.Members.Count == 1)
        {
            companies.RemoveAt(index);
        }
        else
        {
            companies[index] = company with { Members = [.. company.Members.Where(m => !string.Equals(m, character, StringComparison.Ordinal))] };
        }
    }

    private static int IndexOf(List<Company> companies, string character)
    {
        int index = companies.FindIndex(c => c.Members.Contains(character, StringComparer.Ordinal));
        return index >= 0 ? index : throw new InvalidOperationException($"The character '{character}' is in no company.");
    }
}
