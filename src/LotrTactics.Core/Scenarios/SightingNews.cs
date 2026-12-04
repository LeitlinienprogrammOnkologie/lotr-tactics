namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Which of the sightings of companies that detection makes the chronicle writes (design §9, §11, §16; ticket 32),
/// scenario data with the detection reach, so that a war of many factions isn't told as a long list of friends seeing each
/// other. Every sighting renews its faction's beliefs whatever these say, so they change what a run's chronicle reads and
/// nothing a run does.
/// </summary>
public sealed record SightingNews
{
    /// <summary>The values of a scenario that sets none, which write every sighting that is news after a day unseen.</summary>
    public static SightingNews Default { get; } = new();

    /// <summary>
    /// How many days a faction must have gone without seeing a company before a sighting of it where the faction last saw
    /// it is news again: at the same place, or on the same route heading the same way. A sighting of a company the faction
    /// has never seen, or saw somewhere else, is always news, and a second sighting of a company on one day never is. 0 or
    /// more; 0 makes the first sighting of a company each day news, and the default of 1 a sighting after a day unseen.
    /// </summary>
    public int NewsAgainAfterDays { get; init; } = 1;

    /// <summary>
    /// Whether the chronicle writes only sightings of a company on a side hostile to the faction that made it, each as it
    /// is that day: the company's sides are those of its members who act, as in an encounter (design §9). A sighting of
    /// one detection that it leaves out isn't written for that faction, so the entry is known only to those it writes it
    /// for. False by default, which writes the news of every company.
    /// </summary>
    public bool HostileOnly { get; init; }
}
